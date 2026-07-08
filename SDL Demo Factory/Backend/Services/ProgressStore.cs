using System.Collections.Concurrent;
using System.Text.Json;
using Azure;
using Azure.Data.Tables;
using DemoFactory.Functions.Models;

namespace DemoFactory.Functions.Services;

public record PipelineProgress(int Percent, string Step, string Message);

/// <summary>
/// Tracks pipeline progress and results. Kept in-memory for speed and mirrored to
/// Table Storage so a long-running render survives a worker recycle or a page reload
/// (the client can re-fetch the result even after the in-memory copy is gone).
/// </summary>
public static class ProgressStore
{
    private static readonly ConcurrentDictionary<string, PipelineProgress> _progress = new();
    private static readonly ConcurrentDictionary<string, PipelineResult> _results = new();
    private static readonly Lazy<TableClient?> _table = new(CreateTable);

    private static TableClient? CreateTable()
    {
        try
        {
            var conn = Environment.GetEnvironmentVariable("AzureWebJobsStorage");
            if (string.IsNullOrWhiteSpace(conn)) return null;
            var client = new TableClient(conn, "pipelinejobs");
            client.CreateIfNotExists();
            return client;
        }
        catch
        {
            return null; // Durability is best-effort; never block the pipeline on storage.
        }
    }

    public static void Update(string deckId, int percent, string step, string message)
    {
        _progress[deckId] = new PipelineProgress(percent, step, message);
        try
        {
            _table.Value?.UpsertEntity(new TableEntity("PROGRESS", deckId)
            {
                ["Percent"] = percent,
                ["Step"] = step,
                ["Message"] = message,
            }, TableUpdateMode.Replace);
        }
        catch { /* best-effort */ }
    }

    public static PipelineProgress? Get(string deckId)
    {
        if (_progress.TryGetValue(deckId, out var p)) return p;
        try
        {
            var t = _table.Value;
            if (t != null)
            {
                var e = t.GetEntity<TableEntity>("PROGRESS", deckId).Value;
                var prog = new PipelineProgress(
                    e.GetInt32("Percent") ?? 0,
                    e.GetString("Step") ?? "Unknown",
                    e.GetString("Message") ?? string.Empty);
                _progress[deckId] = prog;
                return prog;
            }
        }
        catch (RequestFailedException ex) when (ex.Status == 404) { }
        catch { /* best-effort */ }
        return null;
    }

    public static void SetResult(string deckId, PipelineResult result)
    {
        _results[deckId] = result;
        try
        {
            _table.Value?.UpsertEntity(new TableEntity("RESULT", deckId)
            {
                ["Success"] = result.Success,
                ["Message"] = result.Message,
                ["OutputPath"] = result.OutputPath,
                ["SubtitlePath"] = result.SubtitlePath,
                ["ErrorsJson"] = JsonSerializer.Serialize(result.Errors),
            }, TableUpdateMode.Replace);
        }
        catch { /* best-effort */ }
    }

    public static PipelineResult? GetResult(string deckId)
    {
        if (_results.TryGetValue(deckId, out var r)) return r;
        try
        {
            var t = _table.Value;
            if (t != null)
            {
                var e = t.GetEntity<TableEntity>("RESULT", deckId).Value;
                var errorsJson = e.GetString("ErrorsJson");
                var res = new PipelineResult
                {
                    Success = e.GetBoolean("Success") ?? false,
                    Message = e.GetString("Message") ?? string.Empty,
                    OutputPath = e.GetString("OutputPath"),
                    SubtitlePath = e.GetString("SubtitlePath"),
                    Errors = string.IsNullOrEmpty(errorsJson)
                        ? []
                        : JsonSerializer.Deserialize<List<string>>(errorsJson) ?? [],
                };
                _results[deckId] = res;
                return res;
            }
        }
        catch (RequestFailedException ex) when (ex.Status == 404) { }
        catch { /* best-effort */ }
        return null;
    }

    public static void Remove(string deckId)
    {
        _progress.TryRemove(deckId, out _);
        _results.TryRemove(deckId, out _);
        try
        {
            var t = _table.Value;
            if (t != null)
            {
                t.DeleteEntity("PROGRESS", deckId);
                t.DeleteEntity("RESULT", deckId);
            }
        }
        catch { /* best-effort */ }
    }
}
