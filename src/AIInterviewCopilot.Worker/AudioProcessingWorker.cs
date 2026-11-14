using AIInterviewCopilot.Application.Interfaces;
using AIInterviewCopilot.Domain.Enums;
using AIInterviewCopilot.Domain.Events;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AIInterviewCopilot.Worker;

public class AudioProcessingWorker : BackgroundService
{
    private readonly IAudioCaptureService _audioCapture;
    private readonly IEnumerable<ISpeechToTextProvider> _sttProviders;
    private readonly IQuestionDetectionService _questionDetection;
    private readonly IInternalEventBus _eventBus;
    private readonly ILogger<AudioProcessingWorker> _logger;

    public AudioProcessingWorker(
        IAudioCaptureService audioCapture,
        IEnumerable<ISpeechToTextProvider> sttProviders,
        IQuestionDetectionService questionDetection,
        IInternalEventBus eventBus,
        ILogger<AudioProcessingWorker> logger)
    {
        _audioCapture = audioCapture;
        _sttProviders = sttProviders;
        _questionDetection = questionDetection;
        _eventBus = eventBus;
        _logger = logger;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("AudioProcessingWorker started.");

        // Subscribe to audio chunks and forward to active speech provider
        _eventBus.SubscribeAsync<AudioChunkReceivedEvent>(async e =>
        {
            var provider = _sttProviders.FirstOrDefault(p => p.IsActive) ?? _sttProviders.FirstOrDefault();
            if (provider != null)
            {
                await provider.ProcessAudioChunkAsync(e.Source, e.PcmData, stoppingToken);
            }
        });

        // Initialize active STT provider
        var defaultStt = _sttProviders.FirstOrDefault();
        if (defaultStt != null)
        {
            _ = defaultStt.InitializeAsync("en-IN", stoppingToken);
        }

        return Task.CompletedTask;
    }

    public override Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("AudioProcessingWorker stopping.");
        _audioCapture.Dispose();
        return base.StopAsync(cancellationToken);
    }
}

