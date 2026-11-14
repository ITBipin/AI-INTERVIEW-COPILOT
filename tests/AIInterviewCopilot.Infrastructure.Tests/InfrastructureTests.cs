using System.IO;
using AIInterviewCopilot.Domain.Entities;
using AIInterviewCopilot.Infrastructure.Data;
using AIInterviewCopilot.Infrastructure.Security;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AIInterviewCopilot.Infrastructure.Tests;

public class InfrastructureTests : IDisposable
{
    private readonly string _tempVaultDir;

    public InfrastructureTests()
    {
        _tempVaultDir = Path.Combine(Path.GetTempPath(), "AICopilot_TestVault_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempVaultDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempVaultDir))
        {
            try { Directory.Delete(_tempVaultDir, true); } catch { }
        }
    }

    [Fact]
    public void DpapiSecureStorage_EncryptsAndDecryptsProperly()
    {
        var service = new DpapiSecureStorageService(_tempVaultDir);
        string key = "OpenAI_ApiKey";
        string secret = "sk-test-secret-key-1234567890abcdef";

        service.SaveSecret(key, secret);

        Assert.True(service.HasSecret(key));
        var retrieved = service.GetSecret(key);
        Assert.Equal(secret, retrieved);

        service.DeleteSecret(key);
        Assert.False(service.HasSecret(key));
        Assert.Null(service.GetSecret(key));
    }

    [Fact]
    public async Task DatabaseInitializer_SeedsDefaultProfileAndHotkeys()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        using var context = new AppDbContext(options);
        var initializer = new DatabaseInitializer(context, NullLogger<DatabaseInitializer>.Instance);
        await initializer.InitializeAsync();

        var profile = await context.UserProfiles.FirstOrDefaultAsync();
        Assert.NotNull(profile);
        Assert.Equal(10, profile.YearsOfExperience);
        Assert.Contains("Senior Full-Stack .NET Developer", profile.Title);

        var project = await context.Projects.FirstOrDefaultAsync(p => p.ProjectName == "JETT Visa Platform");
        Assert.NotNull(project);
        Assert.Equal("Musafir.com", project.ClientName);

        var hotkeys = await context.Hotkeys.ToListAsync();
        Assert.NotEmpty(hotkeys);
        Assert.Contains(hotkeys, h => h.ActionName == "ToggleSession");
        Assert.Contains(hotkeys, h => h.ActionName == "GenerateAnswer");
    }
}
