using System.Collections.Concurrent;
using DemoFactory.Functions.Models;

namespace DemoFactory.Functions.Services;

public record PipelineProgress(int Percent, string Step, string Message);

public static class ProgressStore
{
    private static readonly ConcurrentDictionary<string, PipelineProgress> _progress = new();
    private static readonly ConcurrentDictionary<string, PipelineResult> _results = new();

    public static void Update(string deckId, int percent, string step, string message)
    {
        _progress[deckId] = new PipelineProgress(percent, step, message);
    }

    public static PipelineProgress? Get(string deckId)
    {
        return _progress.TryGetValue(deckId, out var p) ? p : null;
    }

    public static void SetResult(string deckId, PipelineResult result)
    {
        _results[deckId] = result;
    }

    public static PipelineResult? GetResult(string deckId)
    {
        return _results.TryGetValue(deckId, out var r) ? r : null;
    }

    public static void Remove(string deckId)
    {
        _progress.TryRemove(deckId, out _);
        _results.TryRemove(deckId, out _);
    }
}
