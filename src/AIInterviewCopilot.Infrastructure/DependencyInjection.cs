using System.IO;
using System.Net.Http;
using AIInterviewCopilot.Application.Interfaces;
using AIInterviewCopilot.Domain.Repositories;
using AIInterviewCopilot.Infrastructure.Ai;
using AIInterviewCopilot.Infrastructure.Audio;
using AIInterviewCopilot.Infrastructure.Data;
using AIInterviewCopilot.Infrastructure.Documents;
using AIInterviewCopilot.Infrastructure.Rag;
using AIInterviewCopilot.Infrastructure.Screen;
using AIInterviewCopilot.Infrastructure.Security;
using AIInterviewCopilot.Infrastructure.Speech;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AIInterviewCopilot.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        var appDataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AIInterviewCopilot");

        if (!Directory.Exists(appDataDir))
        {
            Directory.CreateDirectory(appDataDir);
        }

        var dbPath = Path.Combine(appDataDir, "ai_copilot.db");
        var configConn = configuration.GetConnectionString("DefaultConnection");
        var connectionString = !string.IsNullOrWhiteSpace(configConn) 
            ? configConn 
            : $"Data Source={dbPath}";

        services.AddDbContext<AppDbContext>(options =>
        {
            options.UseSqlite(connectionString);
        });

        services.AddScoped(typeof(IRepository<>), typeof(EfRepository<>));
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<DatabaseInitializer>();

        // Secure storage
        services.AddSingleton<ISecureStorageService, DpapiSecureStorageService>();

        // Audio & Speech
        services.AddSingleton<HttpClient>();
        services.AddSingleton<IAudioCaptureService, AudioCaptureService>();
        services.AddSingleton<ISpeechToTextProvider, WhisperCompatibleProvider>();
        services.AddSingleton<ISpeechToTextProvider, AzureSpeechProvider>();

        // AI Providers
        services.AddSingleton<IAiProvider, OpenAiProvider>();
        services.AddSingleton<IAiProvider, AzureOpenAiProvider>();

        // RAG & Document Extraction
        services.AddSingleton<IDocumentExtractor, DocumentExtractor>();
        services.AddSingleton<IVectorStore, LocalVectorStore>();

        // Screen Intelligence & OCR
        services.AddSingleton<IScreenCaptureService, ScreenCaptureService>();
        services.AddSingleton<IOcrService, OcrService>();

        return services;
    }
}
