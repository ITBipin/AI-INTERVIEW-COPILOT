# AI Interview Copilot — Interfaces and Internal APIs

## 1. Internal Interfaces

All external integrations and internal components are governed by strongly-typed interfaces in `AIInterviewCopilot.Application.Interfaces`:

### Audio & Speech Recognition

```csharp
public interface IAudioCaptureService : IDisposable
{
    bool IsSystemAudioCapturing { get; }
    bool IsMicrophoneCapturing { get; }
    IReadOnlyList<AudioDeviceInfo> GetAudioOutputDevices();
    IReadOnlyList<AudioDeviceInfo> GetMicrophoneDevices();
    void StartSystemAudioCapture(string? deviceId = null, int sampleRate = 16000);
    void StopSystemAudioCapture();
    void StartMicrophoneCapture(string? deviceId = null, int sampleRate = 16000);
    void StopMicrophoneCapture();
    void SetMicrophoneMute(bool isMuted);
}

public interface ISpeechToTextProvider : IDisposable
{
    string ProviderName { get; }
    bool IsActive { get; }
    Task InitializeAsync(string language = "en-IN", CancellationToken cancellationToken = default);
    Task ProcessAudioChunkAsync(AudioSourceType source, byte[] pcmData, CancellationToken cancellationToken = default);
    Task StopAsync(CancellationToken cancellationToken = default);
}
```

### Smart Question Detection & Lifecycle

```csharp
public interface IQuestionDetectionService
{
    QuestionDetectionMode DetectionMode { get; set; }
    TimeSpan SilenceThreshold { get; set; }
    void EnqueueTranscript(TranscriptSegment segment);
    event EventHandler<QuestionDetectedEvent>? OnQuestionDetected;
    void Reset();
}
```

### AI Completion & Provider Engine

```csharp
public interface IAiProvider
{
    AiProviderType ProviderType { get; }
    string Name { get; }
    Task<bool> HealthCheckAsync(CancellationToken cancellationToken = default);
    Task<AiCompletionResponse> GenerateAnswerAsync(
        AiCompletionRequest request,
        Action<string>? onTokenStreamed = null,
        CancellationToken cancellationToken = default);
    Task<string> AnalyzeImageAsync(
        byte[] imageBytes,
        string prompt,
        CancellationToken cancellationToken = default);
}
```

### Secure Storage (DPAPI)

```csharp
public interface ISecureStorageService
{
    void SaveSecret(string key, string secret);
    string? GetSecret(string key);
    void DeleteSecret(string key);
    bool HasSecret(string key);
}
```

