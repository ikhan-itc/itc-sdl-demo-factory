using System.Collections.Concurrent;

namespace DemoFactory.Functions.Services;

public record PipelineProgress(int Percent, string Step, string Message);

public static class ProgressStore
{
    private static readonly ConcurrentDictionary<string, PipelineProgress> _progress = new();

    public static void Update(string deckId, int percent, string step, string message)
    {
        _progress[deckId] = new PipelineProgress(percent, step, message);
    }

    public static PipelineProgress? Get(string deckId)
    {
        return _progress.TryGetValue(deckId, out var p) ? p : null;
    }

    public static void Remove(string deckId)
    {
        _progress.TryRemove(deckId, out _);
    }
}
