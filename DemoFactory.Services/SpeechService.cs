using DemoFactory.Core.Interfaces;
using Microsoft.CognitiveServices.Speech;
using Microsoft.Extensions.Logging;

namespace DemoFactory.Services;

public class SpeechService : ISpeechService
{
    private readonly string _subscriptionKey;
    private readonly string _region;
    private readonly ILogger<SpeechService> _logger;

    public SpeechService(string subscriptionKey, string region, ILogger<SpeechService> logger)
    {
        _subscriptionKey = subscriptionKey;
        _region = region;
        _logger = logger;
    }

    public async Task<byte[]> GenerateSpeechAsync(string ssml)
    {
        var config = SpeechConfig.FromSubscription(_subscriptionKey, _region);
        config.SetSpeechSynthesisOutputFormat(SpeechSynthesisOutputFormat.Audio16Khz32KBitRateMonoMp3);

        using var synthesizer = new SpeechSynthesizer(config, null);

        var result = await synthesizer.SpeakSsmlAsync(ssml);

        if (result.Reason == ResultReason.SynthesizingAudioCompleted)
        {
            _logger.LogInformation("Speech synthesis succeeded. Audio size: {Size} bytes", result.AudioData.Length);
            return result.AudioData;
        }

        var cancellation = SpeechSynthesisCancellationDetails.FromResult(result);
        _logger.LogError("Speech synthesis failed: {Reason} — {Details}", cancellation.Reason, cancellation.ErrorDetails);
        throw new InvalidOperationException($"TTS failed: {cancellation.Reason} — {cancellation.ErrorDetails}");
    }
}
