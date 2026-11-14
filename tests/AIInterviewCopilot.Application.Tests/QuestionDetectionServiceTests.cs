using AIInterviewCopilot.Application.Common;
using AIInterviewCopilot.Application.Services;
using AIInterviewCopilot.Domain.Entities;
using AIInterviewCopilot.Domain.Enums;
using AIInterviewCopilot.Domain.Events;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AIInterviewCopilot.Application.Tests;

public class QuestionDetectionServiceTests
{
    private readonly InternalEventBus _eventBus = new();

    [Fact]
    public void Scenario1_SimpleDirectQuestion_IsDetected()
    {
        using var service = new QuestionDetectionService(_eventBus, NullLogger<QuestionDetectionService>.Instance);
        string text = "Can you explain the difference between Task.Run and Thread.Start in C#?";

        bool isQuestion = service.IsCompleteQuestion(text, out bool isFollowUp, out double confidence);

        Assert.True(isQuestion);
        Assert.False(isFollowUp);
        Assert.True(confidence > 0.85);
    }

    [Fact]
    public void Scenario2_MultiSentenceQuestion_CriticalScenario_CombinedIntoSingleQuestion()
    {
        using var service = new QuestionDetectionService(_eventBus, NullLogger<QuestionDetectionService>.Instance);
        string text = "Suppose your payment service is failing and the payment gateway has already deducted the amount. How will you handle this situation?";

        bool isQuestion = service.IsCompleteQuestion(text, out bool isFollowUp, out double confidence);

        Assert.True(isQuestion);
        Assert.True(confidence >= 0.9);
    }

    [Fact]
    public void Scenario3_FollowUpQuestion_IdentifiedAsFollowUp()
    {
        using var service = new QuestionDetectionService(_eventBus, NullLogger<QuestionDetectionService>.Instance);
        string text = "And what if the primary database node goes down during the write operation?";

        bool isQuestion = service.IsCompleteQuestion(text, out bool isFollowUp, out double confidence);

        Assert.True(isQuestion);
        Assert.True(isFollowUp);
    }

    [Fact]
    public void Scenario4_IncompleteInterruptedQuestion_DoesNotPrematurelyTrigger()
    {
        using var service = new QuestionDetectionService(_eventBus, NullLogger<QuestionDetectionService>.Instance);
        string incompleteText = "Can you explain microservices architecture and";

        bool isQuestion = service.IsCompleteQuestion(incompleteText, out _, out _);

        // Dangling conjunction at end should NOT be treated as complete
        Assert.False(isQuestion);
    }

    [Fact]
    public void Scenario5_OrdinaryConversationalStatement_DoesNotTriggerAnswer()
    {
        using var service = new QuestionDetectionService(_eventBus, NullLogger<QuestionDetectionService>.Instance);
        string[] statements =
        {
            "Hello, thank you for joining today.",
            "Great, let's move on.",
            "Sounds good.",
            "Can you hear me.",
            "Welcome to the interview."
        };

        foreach (var stmt in statements)
        {
            bool isQuestion = service.IsCompleteQuestion(stmt, out _, out _);
            Assert.False(isQuestion, $"Statement '{stmt}' should not be classified as a question.");
        }
    }

    [Fact]
    public void Scenario6_DuplicateQuestion_IsSuppressed()
    {
        using var service = new QuestionDetectionService(_eventBus, NullLogger<QuestionDetectionService>.Instance);
        service.SilenceThreshold = TimeSpan.FromMilliseconds(50);

        int detectedCount = 0;
        service.OnQuestionDetected += (s, e) => detectedCount++;

        var segment = new TranscriptSegment
        {
            Text = "How does garbage collection work in .NET?"
        };

        service.EnqueueTranscript(segment);
        Thread.Sleep(100);

        service.EnqueueTranscript(segment);
        Thread.Sleep(100);

        Assert.Equal(1, detectedCount);
    }
}

