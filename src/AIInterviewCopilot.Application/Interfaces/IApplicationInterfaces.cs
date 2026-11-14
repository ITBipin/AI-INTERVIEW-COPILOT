using AIInterviewCopilot.Domain.Entities;
using AIInterviewCopilot.Domain.Enums;
using AIInterviewCopilot.Domain.Events;

namespace AIInterviewCopilot.Application.Interfaces;

public interface IInternalEventBus
{
    void Publish<TEvent>(TEvent domainEvent) where TEvent : class;
    IDisposable Subscribe<TEvent>(Action<TEvent> handler) where TEvent : class;
    IDisposable SubscribeAsync<TEvent>(Func<TEvent, Task> handler) where TEvent : class;
}

public interface ISecureStorageService
{
    void SaveSecret(string key, string secret);
    string? GetSecret(string key);
    void DeleteSecret(string key);
    bool HasSecret(string key);
}

public record AudioDeviceInfo(string Id, string Name, bool IsDefault, bool IsOutput);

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

public interface IQuestionDetectionService
{
    QuestionDetectionMode DetectionMode { get; set; }
    TimeSpan SilenceThreshold { get; set; }
    void EnqueueTranscript(TranscriptSegment segment);
    event EventHandler<QuestionDetectedEvent>? OnQuestionDetected;
    void Reset();
}

public record AiCompletionRequest(
    string Question,
    string? ConversationContext = null,
    string? ResumeContext = null,
    string? JobDescriptionContext = null,
    string? ProjectRagContext = null,
    AnswerMode Mode = AnswerMode.Technical,
    AnswerLength Length = AnswerLength.Medium,
    AnswerTone Tone = AnswerTone.NaturalIndianEnglish,
    string? CodeLanguage = "csharp"
);

public record AiCompletionResponse(
    string FullAnswer,
    string Summary,
    string CodeSnippet,
    string CodeLanguage,
    string MermaidDiagram,
    int LatencyMs,
    int PromptTokens,
    int CompletionTokens
);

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

public interface IAnswerOrchestrationService
{
    Task<GeneratedAnswer> GenerateAnswerForQuestionAsync(
        Guid sessionId,
        Guid questionId,
        string questionText,
        AnswerMode mode = AnswerMode.Technical,
        CancellationToken cancellationToken = default);

    Task<GeneratedAnswer> RegenerateAnswerAsync(
        Guid answerId,
        AnswerMode? newMode = null,
        CancellationToken cancellationToken = default);
}

public record ExtractedDocumentContent(
    string RawText,
    string Title,
    DocumentFormatType Format,
    IReadOnlyList<string> ExtractedSkills,
    IReadOnlyList<string> ExtractedExperience,
    IReadOnlyList<string> ExtractedProjects
);

public interface IDocumentExtractor
{
    bool CanHandle(string fileName);
    Task<ExtractedDocumentContent> ExtractAsync(Stream stream, string fileName, CancellationToken cancellationToken = default);
}

public record DocumentChunk(
    Guid DocumentId,
    string Text,
    int ChunkIndex,
    string SectionTitle = ""
);

public record SearchResultItem(
    DocumentChunk Chunk,
    float Score
);

public interface IVectorStore
{
    Task AddChunksAsync(IEnumerable<DocumentChunk> chunks, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SearchResultItem>> SearchSimilarAsync(string query, int maxResults = 5, CancellationToken cancellationToken = default);
    Task ClearAsync(CancellationToken cancellationToken = default);
}

public interface IScreenCaptureService
{
    byte[] CaptureFullScreen();
    byte[] CaptureActiveWindow();
    byte[] CaptureRegion(int x, int y, int width, int height);
}

public interface IOcrService
{
    Task<string> ExtractTextFromImageAsync(byte[] imageBytes, CancellationToken cancellationToken = default);
}

