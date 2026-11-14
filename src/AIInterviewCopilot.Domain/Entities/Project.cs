using AIInterviewCopilot.Domain.Common;

namespace AIInterviewCopilot.Domain.Entities;

public class Project : BaseEntity
{
    public Guid? UserProfileId { get; set; }
    public UserProfile? UserProfile { get; set; }

    public string ProjectName { get; set; } = string.Empty;
    public string ClientName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string TeamSize { get; set; } = string.Empty;
    public string Technologies { get; set; } = string.Empty;
    public string BusinessContext { get; set; } = string.Empty;
    public string ArchitectureDetails { get; set; } = string.Empty;
    public string ScaleContext { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    public ICollection<ProjectDocument> Documents { get; set; } = new List<ProjectDocument>();
}

