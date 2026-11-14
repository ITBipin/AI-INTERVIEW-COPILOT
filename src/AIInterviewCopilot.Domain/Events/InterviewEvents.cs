using AIInterviewCopilot.Domain.Entities;
using AIInterviewCopilot.Domain.Enums;

namespace AIInterviewCopilot.Domain.Events;

public record AudioChunkReceivedEvent(
    AudioSourceType Source,
    byte[] PcmData,
    int BytesRecorded,
    DateTime TimestampUtc
);

public record TranscriptReceivedEvent(
    Guid SessionId,
    AudioSourceType Source,
    string SpeakerLabel,
    string Text,
    bool IsFinal,
    TimeSpan Offset,
    DateTime TimestampUtc
);

public record QuestionDetectedEvent(
    Guid SessionId,
    Guid QuestionId,
    string QuestionText,
    bool IsFollowUp,
    int SequenceNumber,
    DateTime TimestampUtc
);

public record AnswerGenerationStartedEvent(
    Guid SessionId,
    Guid QuestionId,
    string QuestionText,
    AiProviderType Provider,
    DateTime TimestampUtc
);

public record AnswerTokenStreamedEvent(
    Guid SessionId,
    Guid QuestionId,
    string Token
);

public record AnswerGeneratedEvent(
    Guid SessionId,
    Guid QuestionId,
    GeneratedAnswer Answer,
    DateTime TimestampUtc
);

public record ProviderErrorEvent(
    string ProviderName,
    string ErrorMessage,
    Exception? Exception,
    DateTime TimestampUtc
);

public record SessionStartedEvent(
    Guid SessionId,
    SessionMode Mode,
    DateTime TimestampUtc
);

public record SessionStoppedEvent(
    Guid SessionId,
    DateTime TimestampUtc
);

