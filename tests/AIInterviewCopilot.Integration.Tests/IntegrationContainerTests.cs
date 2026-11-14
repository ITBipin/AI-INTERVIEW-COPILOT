using AIInterviewCopilot.Application;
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

public class IntegrationContainerTests : IDisposable
{
    private readonly SqliteConnection _connection;

    public IntegrationContainerTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
    }

    public void Dispose()
    {
        _connection.Dispose();
    }

    [Fact]
    public async Task DiContainer_ResolvesServicesAndExecutesSessionLifecycle()
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = _connection.ConnectionString
            })
            .Build();

        services.AddApplicationServices();
        services.AddInfrastructureServices(configuration);

        // Override DbContext to use open connection for in-memory SQLite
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

            var sessionRepo = scope.ServiceProvider.GetRequiredService<IRepository<InterviewSession>>();
            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

            var session = new InterviewSession
            {
                CompanyName = "Amazon Web Services",
                JobTitle = "Principal Solutions Architect",
                Mode = SessionMode.Live
            };

            await sessionRepo.AddAsync(session);
            await unitOfWork.SaveChangesAsync();

            var retrieved = await sessionRepo.GetByIdAsync(session.Id);
            Assert.NotNull(retrieved);
            Assert.Equal("Amazon Web Services", retrieved.CompanyName);
            Assert.Equal(SessionMode.Live, retrieved.Mode);
        }
    }
}

