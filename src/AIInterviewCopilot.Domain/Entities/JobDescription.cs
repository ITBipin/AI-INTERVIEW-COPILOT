using AIInterviewCopilot.Domain.Common;

namespace AIInterviewCopilot.Domain.Entities;

public class JobDescription : BaseEntity
{
    public string CompanyName { get; set; } = string.Empty;
    public string RoleTitle { get; set; } = string.Empty;
    public string RawText { get; set; } = string.Empty;
    public string ExtractedRequiredSkills { get; set; } = string.Empty;
    public string ExtractedResponsibilities { get; set; } = string.Empty;
    public string ExtractedArchitectureExpectations { get; set; } = string.Empty;
    public string ExtractedCloudTechnologies { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}

