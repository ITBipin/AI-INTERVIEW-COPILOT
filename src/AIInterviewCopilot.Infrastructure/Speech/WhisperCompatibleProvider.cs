using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using AIInterviewCopilot.Application.Interfaces;
using AIInterviewCopilot.Domain.Enums;
using AIInterviewCopilot.Domain.Events;
using Microsoft.Extensions.Logging;

namespace AIInterviewCopilot.Infrastructure.Speech;

public class WhisperCompatibleProvider : ISpeechToTextProvider
{
    private readonly HttpClient _httpClient;
    private readonly ISecureStorageService _secureStorage;
    private readonly IInternalEventBus _eventBus;
    private readonly ILogger<WhisperCompatibleProvider> _logger;

    private readonly MemoryStream _systemAudioBuffer = new();
    private readonly MemoryStream _micAudioBuffer = new();
    private readonly object _systemLock = new();
    private readonly object _micLock = new();

    private string _language = "en-IN";
    private bool _isActive;
    private Guid _currentSessionId = Guid.NewGuid();

    public string ProviderName => "WhisperCompatible";
    public bool IsActive => _isActive;

    public WhisperCompatibleProvider(
        HttpClient httpClient,
        ISecureStorageService secureStorage,
        IInternalEventBus eventBus,
        ILogger<WhisperCompatibleProvider> logger)
    {
        _httpClient = httpClient;
        _secureStorage = secureStorage;
        _eventBus = eventBus;
        _logger = logger;

        _eventBus.Subscribe<SessionStartedEvent>(e => _currentSessionId = e.SessionId);
    }

    public Task InitializeAsync(string language = "en-IN", CancellationToken cancellationToken = default)
    {
        _language = language;
        _isActive = true;
        _logger.LogInformation("WhisperCompatible STT provider initialized with language: {Language}", language);
        return Task.CompletedTask;
    }

    public async Task ProcessAudioChunkAsync(AudioSourceType source, byte[] pcmData, CancellationToken cancellationToken = default)
    {
        if (!_isActive || pcmData.Length == 0) return;

        byte[]? chunkToTranscribe = null;

        if (source == AudioSourceType.SystemAudio)
        {
            lock (_systemLock)
            {
                _systemAudioBuffer.Write(pcmData, 0, pcmData.Length);
                // When accumulated buffer exceeds ~2.0 seconds of 16kHz 16-bit mono (64,000 bytes)
                if (_systemAudioBuffer.Length >= 64000)
                {
                    chunkToTranscribe = _systemAudioBuffer.ToArray();
                    _systemAudioBuffer.SetLength(0);
                }
            }
        }
        else
        {
            lock (_micLock)
            {
                _micAudioBuffer.Write(pcmData, 0, pcmData.Length);
                if (_micAudioBuffer.Length >= 64000)
                {
                    chunkToTranscribe = _micAudioBuffer.ToArray();
                    _micAudioBuffer.SetLength(0);
                }
            }
        }

        if (chunkToTranscribe != null && chunkToTranscribe.Length > 0)
        {
            await TranscribeChunkAsync(source, chunkToTranscribe, cancellationToken);
        }
    }

    private async Task TranscribeChunkAsync(AudioSourceType source, byte[] pcmData, CancellationToken ct)
    {
        string speaker = source == AudioSourceType.SystemAudio ? "Interviewer" : "Candidate";
        string? apiKey = _secureStorage.GetSecret("OpenAI_ApiKey");

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return;
        }

        try
        {
            byte[] wavBytes = WavHeaderHelper.CreateWav(pcmData, 16000, 1, 16);
            using var content = new MultipartFormDataContent();
            var audioContent = new ByteArrayContent(wavBytes);
            audioContent.Headers.ContentType = new MediaTypeHeaderValue("audio/wav");

            content.Add(audioContent, "file", "audio.wav");
            content.Add(new StringContent("whisper-1"), "model");
            content.Add(new StringContent(_language.Split('-')[0]), "language");
            content.Add(new StringContent(".NET, C#, CQRS, Microservices, Azure, Kubernetes, SQL, LINQ, ASP.NET Core"), "prompt");

            using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.openai.com/v1/audio/transcriptions");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
            request.Content = content;

            using var response = await _httpClient.SendAsync(request, ct);
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync(ct);
                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.TryGetProperty("text", out var textElem))
                {
                    string text = textElem.GetString()?.Trim() ?? "";
                    if (!string.IsNullOrWhiteSpace(text) && text.Length > 2)
                    {
                        _eventBus.Publish(new TranscriptReceivedEvent(
                            _currentSessionId,
                            source,
                            speaker,
                            text,
                            true,
                            TimeSpan.Zero,
                            DateTime.UtcNow
                        ));
                    }
                }
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "STT transcription error for {Speaker}.", speaker);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken = default)
    {
        _isActive = false;
        lock (_systemLock) _systemAudioBuffer.SetLength(0);
        lock (_micLock) _micAudioBuffer.SetLength(0);
        return Task.CompletedTask;
    }

    public void Dispose()
    {
        StopAsync().GetAwaiter().GetResult();
        _systemAudioBuffer.Dispose();
        _micAudioBuffer.Dispose();
    }
}

