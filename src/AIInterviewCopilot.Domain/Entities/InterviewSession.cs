using AIInterviewCopilot.Domain.Common;
using AIInterviewCopilot.Domain.Enums;

namespace AIInterviewCopilot.Domain.Entities;

public class InterviewSession : BaseEntity
{
    public string Title { get; set; } = "Interview Session";
    public string CompanyName { get; set; } = string.Empty;
    public string JobTitle { get; set; } = string.Empty;
    public SessionMode Mode { get; set; } = SessionMode.Live;
    public DateTime StartedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? EndedAtUtc { get; set; }
    public bool IsActive { get; set; } = true;
    public string Notes { get; set; } = string.Empty;

    public Guid? ResumeId { get; set; }
    public Resume? Resume { get; set; }

    public Guid? JobDescriptionId { get; set; }
    public JobDescription? JobDescription { get; set; }

    public Guid? SelectedProjectId { get; set; }
    public Project? SelectedProject { get; set; }

    public ICollection<TranscriptSegment> TranscriptSegments { get; set; } = new List<TranscriptSegment>();
    public ICollection<InterviewQuestion> Questions { get; set; } = new List<InterviewQuestion>();
    public ICollection<ContextMemory> ContextMemories { get; set; } = new List<ContextMemory>();
}

