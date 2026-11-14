using AIInterviewCopilot.Application;
using AIInterviewCopilot.Application.Interfaces;
using AIInterviewCopilot.Domain.Entities;
using AIInterviewCopilot.Domain.Enums;
using AIInterviewCopilot.Domain.Repositories;
using AIInterviewCopilot.Infrastructure;
using AIInterviewCopilot.Infrastructure.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AIInterviewCopilot.Integration.Tests;

public class EndToEndWorkflowTests : IDisposable
{
    private readonly SqliteConnection _connection;

    public EndToEndWorkflowTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
    }

    public void Dispose()
    {
        _connection.Dispose();
    }

    [Fact]
    public async Task FullInterviewWorkflow_LiveAndManualModes_ProduceAndPersistAnswers()
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().Build();

        services.AddLogging();
        services.AddApplicationServices();
        services.AddInfrastructureServices(configuration);

        // In-memory db override
        services.AddScoped(_ =>
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(_connection)
                .Options;
            return new AppDbContext(options);
        });

        var provider = services.BuildServiceProvider();

        using (var scope = provider.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.EnsureCreatedAsync();

            var orchestrator = scope.ServiceProvider.GetRequiredService<IAnswerOrchestrationService>();
            var sessionRepo = scope.ServiceProvider.GetRequiredService<IRepository<InterviewSession>>();
            var questionRepo = scope.ServiceProvider.GetRequiredService<IRepository<InterviewQuestion>>();
            var answerRepo = scope.ServiceProvider.GetRequiredService<IRepository<GeneratedAnswer>>();
            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

            // 1. Create and Start Interview Session
            var session = new InterviewSession
            {
                CompanyName = "Microsoft Corporation",
                JobTitle = "Principal Software Engineering Lead",
                Mode = SessionMode.Live,
                StartedAtUtc = DateTime.UtcNow
            };
            await sessionRepo.AddAsync(session);
            await unitOfWork.SaveChangesAsync();

            // 2. Question detected in session
            var questionId = Guid.NewGuid();
            var answer = await orchestrator.GenerateAnswerForQuestionAsync(
                session.Id,
                questionId,
                "Can you explain CQRS in your JETT Visa Platform project at Musafir.com?",
                AnswerMode.Technical);

            // 3. Verify answer was synthesized with expected context and persisted
            Assert.NotNull(answer);
            Assert.NotEmpty(answer.Content);
            Assert.Contains("CQRS", answer.Content);
            Assert.Equal(questionId, answer.InterviewQuestionId);

            var savedAnswers = await answerRepo.GetAllAsync();
            Assert.NotEmpty(savedAnswers);
            Assert.Contains(savedAnswers, a => a.InterviewQuestionId == questionId);

            // 4. Verify question status is AnswerReady
            var savedQuestion = await questionRepo.GetByIdAsync(questionId);
            Assert.NotNull(savedQuestion);
            Assert.Equal(QuestionStatus.AnswerReady, savedQuestion.Status);

            // 5. Complete session
            session.IsActive = false;
            session.EndedAtUtc = DateTime.UtcNow;
            await sessionRepo.UpdateAsync(session);
            await unitOfWork.SaveChangesAsync();

            var completedSession = await sessionRepo.GetByIdAsync(session.Id);
            Assert.NotNull(completedSession);
            Assert.False(completedSession.IsActive);
        }
    }
}
