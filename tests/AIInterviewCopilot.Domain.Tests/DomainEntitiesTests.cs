using AIInterviewCopilot.Domain.Entities;
using AIInterviewCopilot.Domain.Enums;
using Xunit;

namespace AIInterviewCopilot.Domain.Tests;

public class DomainEntitiesTests
{
    [Fact]
    public void BaseEntity_WhenCreated_HasNonEmptyGuidAndUtcTimestamp()
    {
        var profile = new UserProfile();

        Assert.NotEqual(Guid.Empty, profile.Id);
        Assert.True((DateTime.UtcNow - profile.CreatedAtUtc).TotalSeconds < 5);
        Assert.Null(profile.UpdatedAtUtc);
    }

    [Fact]
    public void InterviewQuestion_Defaults_AreCorrect()
    {
        var question = new InterviewQuestion
        {
            QuestionText = "How do you optimize EF Core queries in high-load scenarios?"
        };

        Assert.Equal(QuestionStatus.Captured, question.Status);
        Assert.False(question.IsFollowUp);
        Assert.NotNull(question.Answers);
        Assert.Empty(question.Answers);
    }

    [Fact]
    public void Project_JettVisaPlatform_ContainsExpectedDetails()
    {
        var project = new Project
        {
            ProjectName = "JETT Visa Platform",
            ClientName = "Musafir.com",
            Role = "Technical Lead",
            Technologies = ".NET 8, C#, Microservices, CQRS, MongoDB, Azure",
            ScaleContext = "2M+ leads. 30M+ interactions."
        };

        Assert.Equal("Musafir.com", project.ClientName);
        Assert.Equal("Technical Lead", project.Role);
        Assert.Contains("CQRS", project.Technologies);
        Assert.Contains("2M+", project.ScaleContext);
    }

    [Fact]
    public void GeneratedAnswer_SupportsMultipleStylesAndModes()
    {
        var answer = new GeneratedAnswer
        {
            Content = "We implemented CQRS to decouple writes from reads.",
            Mode = AnswerMode.Technical,
            Length = AnswerLength.Medium,
            Tone = AnswerTone.NaturalIndianEnglish,
            CodeLanguage = "csharp",
            LatencyMs = 850
        };

        Assert.Equal(AnswerMode.Technical, answer.Mode);
        Assert.Equal(AnswerTone.NaturalIndianEnglish, answer.Tone);
        Assert.Equal(850, answer.LatencyMs);
    }
}

