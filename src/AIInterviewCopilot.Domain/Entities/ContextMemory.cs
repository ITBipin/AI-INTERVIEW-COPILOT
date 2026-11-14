using AIInterviewCopilot.Domain.Common;

namespace AIInterviewCopilot.Domain.Entities;

public class ContextMemory : BaseEntity
{
    public Guid InterviewSessionId { get; set; }
    public InterviewSession? InterviewSession { get; set; }

    public int SequenceNumber { get; set; }
    public string Summary { get; set; } = string.Empty;
    public string KeyTopicsDiscussed { get; set; } = string.Empty;
    public string KeyTechnicalDecisions { get; set; } = string.Empty;
    public int TokenEstimate { get; set; }
}

