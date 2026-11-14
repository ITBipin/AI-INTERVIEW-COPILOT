using AIInterviewCopilot.Domain.Common;
using AIInterviewCopilot.Domain.Enums;

namespace AIInterviewCopilot.Domain.Entities;

public class TranscriptSegment : BaseEntity
{
    public Guid InterviewSessionId { get; set; }
    public InterviewSession? InterviewSession { get; set; }

    public AudioSourceType SourceType { get; set; } = AudioSourceType.SystemAudio;
    public string SpeakerLabel { get; set; } = "Interviewer";
    public string Text { get; set; } = string.Empty;
    public bool IsFinal { get; set; } = true;
    public double Confidence { get; set; } = 1.0;
    public TimeSpan OffsetTimestamp { get; set; } = TimeSpan.Zero;
    public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;
}

