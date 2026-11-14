using AIInterviewCopilot.Domain.Common;
using AIInterviewCopilot.Domain.Enums;

namespace AIInterviewCopilot.Domain.Entities;

public class ProjectDocument : BaseEntity
{
    public Guid ProjectId { get; set; }
    public Project? Project { get; set; }

    public string Title { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public DocumentFormatType Format { get; set; } = DocumentFormatType.Txt;
    public string Content { get; set; } = string.Empty;
    public int ChunkCount { get; set; }
    public bool IsEmbedded { get; set; }
}

