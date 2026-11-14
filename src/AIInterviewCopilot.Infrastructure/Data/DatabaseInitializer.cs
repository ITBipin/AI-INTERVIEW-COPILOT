using AIInterviewCopilot.Domain.Entities;
using AIInterviewCopilot.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AIInterviewCopilot.Infrastructure.Data;

public class DatabaseInitializer
{
    private readonly AppDbContext _context;
    private readonly ILogger<DatabaseInitializer> _logger;

    public DatabaseInitializer(AppDbContext context, ILogger<DatabaseInitializer> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task InitializeAsync()
    {
        try
        {
            _logger.LogInformation("Ensuring SQLite database and tables are created...");
            await _context.Database.EnsureCreatedAsync();

            // Seed default UserProfile if none exists
            if (!await _context.UserProfiles.AnyAsync())
            {
                var defaultProfile = new UserProfile
                {
                    FullName = "Candidate",
                    Title = "Senior Full-Stack .NET Developer / Technical Lead",
                    YearsOfExperience = 10,
                    Summary = "Senior Full-Stack .NET Developer with ~10 years of experience leading engineering teams, designing resilient microservices architectures on Azure, and delivering high-throughput enterprise platforms using C#, ASP.NET Core, Angular/React, and SQL/NoSQL databases.",
                    PrimarySkills = "C#, .NET 8/9/10, ASP.NET Core, Web API, EF Core, Microservices, CQRS, Event-Driven Architecture, Azure (App Services, Service Bus, Cosmos DB, Functions), Angular, React, SQL Server, MongoDB, Redis, Docker, Kubernetes, CI/CD",
                    IsDefault = true
                };
                await _context.UserProfiles.AddAsync(defaultProfile);
                await _context.SaveChangesAsync();

                // Seed initial Project: JETT Visa Platform (from Section 9)
                var jettProject = new Project
                {
                    UserProfileId = defaultProfile.Id,
                    ProjectName = "JETT Visa Platform",
                    ClientName = "Musafir.com",
                    Role = "Technical Lead",
                    TeamSize = "4 developers",
                    Technologies = ".NET 8, C#, Microservices, CQRS, MongoDB, Azure, Docker, GitHub Actions, SonarQube",
                    BusinessContext = "Comprehensive B2B visa-management platform handling complex country-specific visa rules, partner & vendor management, automated visa document validation and processing, consular appointment booking, multi-currency payment processing, and end-to-end visa application lifecycle approval/rejection workflows.",
                    ArchitectureDetails = "Designed with Clean Architecture and CQRS patterns separating command and query pipelines. Utilizes asynchronous message queues for visa document OCR & verification pipelines, resilient external embassy API integration with Polly circuit breakers, and MongoDB for flexible multi-jurisdictional visa schema definitions.",
                    ScaleContext = "High-volume operational scale handling 2M+ candidate leads and 30M+ transactional user & system interactions.",
                    IsActive = true
                };
                await _context.Projects.AddAsync(jettProject);

                // Seed default hotkeys
                var defaultHotkeys = new List<HotkeyConfig>
                {
                    new() { ActionName = "ToggleSession", Description = "Start / Stop Session", Key = "S", Ctrl = true, Shift = true },
                    new() { ActionName = "GenerateAnswer", Description = "Trigger Immediate Answer", Key = "Space", Ctrl = true, Shift = true },
                    new() { ActionName = "ToggleOverlay", Description = "Show / Hide Floating Overlay", Key = "H", Ctrl = true, Shift = true },
                    new() { ActionName = "ScreenSelection", Description = "Trigger Screen Analysis", Key = "A", Ctrl = true, Shift = true },
                    new() { ActionName = "CopyAnswer", Description = "Copy Latest Answer", Key = "C", Ctrl = true, Shift = true },
                    new() { ActionName = "RegenerateAnswer", Description = "Regenerate Last Answer", Key = "R", Ctrl = true, Shift = true },
                    new() { ActionName = "ClearAnswer", Description = "Clear Answer View", Key = "X", Ctrl = true, Shift = true }
                };
                await _context.Hotkeys.AddRangeAsync(defaultHotkeys);

                // Seed default AppSettings
                var defaultSettings = new List<AppSetting>
                {
                    new() { Key = "AI:DefaultProvider", Value = "OpenAI", Category = "AI", Description = "Active AI completion provider" },
                    new() { Key = "AI:OpenAI:Model", Value = "gpt-4o", Category = "AI", Description = "OpenAI model name" },
                    new() { Key = "AI:AzureOpenAI:Endpoint", Value = "", Category = "AI", Description = "Azure OpenAI endpoint URL" },
                    new() { Key = "AI:AzureOpenAI:Deployment", Value = "gpt-4o", Category = "AI", Description = "Azure OpenAI deployment name" },
                    new() { Key = "AI:Temperature", Value = "0.4", Category = "AI", Description = "Model temperature" },
                    new() { Key = "AI:MaxTokens", Value = "1200", Category = "AI", Description = "Max completion tokens" },
                    new() { Key = "Speech:Provider", Value = "WhisperCompatible", Category = "Speech", Description = "Speech-to-text provider" },
                    new() { Key = "Speech:Language", Value = "en-IN", Category = "Speech", Description = "Recognition language" },
                    new() { Key = "Audio:EnableSystemAudio", Value = "true", Category = "Audio", Description = "Capture interviewer audio" },
                    new() { Key = "Audio:EnableMicrophone", Value = "false", Category = "Audio", Description = "Capture candidate microphone" },
                    new() { Key = "Interview:Mode", Value = "Live", Category = "Interview", Description = "Interview mode" },
                    new() { Key = "Interview:PauseThresholdSeconds", Value = "2.5", Category = "Interview", Description = "Silence pause duration" },
                    new() { Key = "Interview:AnswerLength", Value = "Medium", Category = "Interview", Description = "Answer length" },
                    new() { Key = "Interview:AnswerTone", Value = "NaturalIndianEnglish", Category = "Interview", Description = "Answer tone" },
                    new() { Key = "UI:Theme", Value = "Dark", Category = "UI", Description = "Dashboard theme" },
                    new() { Key = "UI:OverlayOpacity", Value = "0.92", Category = "UI", Description = "Floating overlay opacity" }
                };
                await _context.AppSettings.AddRangeAsync(defaultSettings);

                await _context.SaveChangesAsync();
                _logger.LogInformation("Database seeded successfully with initial profiles, projects, settings, and hotkeys.");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while initializing the database.");
            throw;
        }
    }
}

