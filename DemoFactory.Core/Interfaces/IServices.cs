using DemoFactory.Core.Models;

namespace DemoFactory.Core.Interfaces;

public interface ISsmlService
{
    string GenerateSsml(Slide slide);
}

public interface ISpeechService
{
    Task<byte[]> GenerateSpeechAsync(string ssml);
}

public interface ITimingService
{
    TimingMap ExtractTimings(string json);
    TimingMap ExtractTimings(Dictionary<string, Dictionary<string, double>> data);
}

public interface IDataverseService
{
    Task SaveTimingAsync(TimingMap timing);
    Task<TimingMap?> GetTimingAsync(string slideId);
    Task<List<TimingMap>> GetAllTimingsAsync(string deckId);
}

public interface IPowerPointService
{
    void ApplyTimings(string pptxPath, IEnumerable<TimingMap> timings);
    Task<List<ScriptBlock>> ExtractScriptAsync(string pptxPath);
}

public interface IOrchestrationService
{
    Task<PipelineResult> RunAsync(DemoDeck deck);
}

public interface ISecretProvider
{
    Task<string> GetSecretAsync(string secretName);
}

public interface IAudioStorageService
{
    Task<string> UploadAudioAsync(string slideId, byte[] audioData);
    Task<byte[]> DownloadAudioAsync(string blobUri);
}

public interface IVideoExportService
{
    Task<string> ExportVideoAsync(string pptxPath, IEnumerable<string> audioFiles, string outputPath);
}
