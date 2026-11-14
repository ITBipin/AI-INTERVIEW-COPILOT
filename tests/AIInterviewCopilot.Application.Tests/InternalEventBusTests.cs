using AIInterviewCopilot.Application.Common;
using AIInterviewCopilot.Domain.Enums;
using AIInterviewCopilot.Domain.Events;
using Xunit;

namespace AIInterviewCopilot.Application.Tests;

public class InternalEventBusTests
{
    [Fact]
    public void Publish_SynchronousHandler_ReceivesEvent()
    {
        var bus = new InternalEventBus();
        string receivedQuestion = "";
        using var sub = bus.Subscribe<QuestionDetectedEvent>(e =>
        {
            receivedQuestion = e.QuestionText;
        });

        bus.Publish(new QuestionDetectedEvent(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Explain garbage collection in .NET",
            false,
            1,
            DateTime.UtcNow));

        Assert.Equal("Explain garbage collection in .NET", receivedQuestion);
    }

    [Fact]
    public void Unsubscribe_StopsReceivingEvents()
    {
        var bus = new InternalEventBus();
        int callCount = 0;
        var sub = bus.Subscribe<SessionStartedEvent>(e =>
        {
            callCount++;
        });

        bus.Publish(new SessionStartedEvent(Guid.NewGuid(), SessionMode.Live, DateTime.UtcNow));
        Assert.Equal(1, callCount);

        sub.Dispose();

        bus.Publish(new SessionStartedEvent(Guid.NewGuid(), SessionMode.Live, DateTime.UtcNow));
        Assert.Equal(1, callCount);
    }

    [Fact]
    public async Task Publish_AsyncHandler_ExecutesSuccessfully()
    {
        var bus = new InternalEventBus();
        var tcs = new TaskCompletionSource<string>();

        using var sub = bus.SubscribeAsync<TranscriptReceivedEvent>(e =>
        {
            tcs.SetResult(e.Text);
            return Task.CompletedTask;
        });

        bus.Publish(new TranscriptReceivedEvent(
            Guid.NewGuid(),
            AudioSourceType.SystemAudio,
            "Interviewer",
            "Can you explain dependency injection?",
            true,
            TimeSpan.Zero,
            DateTime.UtcNow));

        var result = await tcs.Task.WaitAsync(TimeSpan.FromSeconds(2));
        Assert.Equal("Can you explain dependency injection?", result);
    }
}

