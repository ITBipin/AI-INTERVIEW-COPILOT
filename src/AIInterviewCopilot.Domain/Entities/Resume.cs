using AIInterviewCopilot.Domain.Common;
using AIInterviewCopilot.Domain.Enums;

namespace AIInterviewCopilot.Domain.Entities;

public class Resume : BaseEntity
{
    public Guid UserProfileId { get; set; }
    public UserProfile? UserProfile { get; set; }

    public string Title { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public DocumentFormatType Format { get; set; } = DocumentFormatType.Txt;
    public string RawContent { get; set; } = string.Empty;
    public string ExtractedSkills { get; set; } = string.Empty;
    public string ExtractedExperience { get; set; } = string.Empty;
    public string ExtractedProjects { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}

