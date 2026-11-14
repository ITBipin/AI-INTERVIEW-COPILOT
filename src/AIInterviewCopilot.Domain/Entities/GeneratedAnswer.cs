using AIInterviewCopilot.Domain.Common;
using AIInterviewCopilot.Domain.Enums;

namespace AIInterviewCopilot.Domain.Entities;

public class GeneratedAnswer : BaseEntity
{
    public Guid InterviewQuestionId { get; set; }
    public InterviewQuestion? InterviewQuestion { get; set; }

    public string Content { get; set; } = string.Empty;
    public string SummaryText { get; set; } = string.Empty;
    public string CodeSnippet { get; set; } = string.Empty;
    public string CodeLanguage { get; set; } = "csharp";
    public string MermaidDiagram { get; set; } = string.Empty;

    public AiProviderType ProviderUsed { get; set; } = AiProviderType.OpenAI;
    public string ModelUsed { get; set; } = string.Empty;
    public AnswerMode Mode { get; set; } = AnswerMode.Technical;
    public AnswerLength Length { get; set; } = AnswerLength.Medium;
    public AnswerTone Tone { get; set; } = AnswerTone.NaturalIndianEnglish;

    public int LatencyMs { get; set; }
    public int PromptTokens { get; set; }
    public int CompletionTokens { get; set; }
    public bool IsRegenerated { get; set; }
}

