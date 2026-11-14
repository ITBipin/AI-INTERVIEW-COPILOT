using AIInterviewCopilot.Domain.Common;
using AIInterviewCopilot.Domain.Enums;

namespace AIInterviewCopilot.Domain.Entities;

public class InterviewQuestion : BaseEntity
{
    public Guid InterviewSessionId { get; set; }
    public InterviewSession? InterviewSession { get; set; }

    public int SequenceNumber { get; set; }
    public string QuestionText { get; set; } = string.Empty;
    public QuestionStatus Status { get; set; } = QuestionStatus.Captured;
    public bool IsFollowUp { get; set; }
    public Guid? ParentQuestionId { get; set; }
    public InterviewQuestion? ParentQuestion { get; set; }

    public double DetectionConfidence { get; set; } = 1.0;
    public int SegmentCountCombined { get; set; } = 1;
    public TimeSpan PauseDurationDetected { get; set; } = TimeSpan.Zero;

    public ICollection<GeneratedAnswer> Answers { get; set; } = new List<GeneratedAnswer>();
}

