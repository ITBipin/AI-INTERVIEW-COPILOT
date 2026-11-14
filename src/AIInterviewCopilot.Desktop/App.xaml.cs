using System.IO;
using System.Windows;
using AIInterviewCopilot.Application;
using AIInterviewCopilot.Desktop.Hotkeys;
using AIInterviewCopilot.Desktop.ViewModels;
using AIInterviewCopilot.Infrastructure;
using AIInterviewCopilot.Infrastructure.Data;
using AIInterviewCopilot.Overlay;
using AIInterviewCopilot.Worker;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;

namespace AIInterviewCopilot.Desktop;

public partial class App : System.Windows.Application
{
    private IHost? _host;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        var logDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AIInterviewCopilot",
            "Logs");

        Directory.CreateDirectory(logDirectory);

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.Console()
            .WriteTo.File(
                Path.Combine(logDirectory, "copilot-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 14)
            .CreateLogger();

        Log.Information("Starting AI Interview Copilot desktop application...");

        try
        {
            _host = Host.CreateDefaultBuilder(e.Args)
                .UseSerilog()
                .ConfigureAppConfiguration((context, config) =>
                {
                    config.SetBasePath(AppContext.BaseDirectory);
                    config.AddJsonFile("appsettings.json", optional: true, reloadOnChange: true);
                })
                .ConfigureServices((context, services) =>
                {
                    services.AddApplicationServices();
                    services.AddInfrastructureServices(context.Configuration);

                    // Background Worker
                    services.AddHostedService<AudioProcessingWorker>();

                    // Hotkeys
                    services.AddSingleton<GlobalHotkeyService>();

                    // Floating Overlay
                    services.AddSingleton<OverlayViewModel>();
                    services.AddSingleton<OverlayWindow>();

                    // ViewModels
                    services.AddSingleton<DashboardViewModel>();
                    services.AddSingleton<LiveInterviewViewModel>();
                    services.AddSingleton<ManualInterviewViewModel>();
                    services.AddSingleton<ResumeManagerViewModel>();
                    services.AddSingleton<JobDescriptionViewModel>();
                    services.AddSingleton<ProjectKnowledgeViewModel>();
                    services.AddSingleton<CodingAssistantViewModel>();
                    services.AddSingleton<ScreenAnalyzerViewModel>();
                    services.AddSingleton<InterviewHistoryViewModel>();
                    services.AddSingleton<AiProviderSettingsViewModel>();
                    services.AddSingleton<AudioSettingsViewModel>();
                    services.AddSingleton<GeneralSettingsViewModel>();
                    services.AddSingleton<MainViewModel>();

                    // Main Window
                    services.AddSingleton<MainWindow>();
                })
                .Build();

            await _host.StartAsync();

            // Initialize SQLite DB and seed initial profile/hotkeys
            using (var scope = _host.Services.CreateScope())
            {
                var initializer = scope.ServiceProvider.GetRequiredService<DatabaseInitializer>();
                await initializer.InitializeAsync();
            }

            var mainWindow = _host.Services.GetRequiredService<MainWindow>();
            MainWindow = mainWindow;
            ShutdownMode = ShutdownMode.OnMainWindowClose;
            mainWindow.Show();
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Application startup failed.");
            MessageBox.Show($"Failed to initialize AI Interview Copilot:\n{ex.Message}", "Startup Error", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        Log.Information("Shutting down AI Interview Copilot...");
        if (_host != null)
        {
            await _host.StopAsync(TimeSpan.FromSeconds(3));
            _host.Dispose();
        }
        Log.CloseAndFlush();
        base.OnExit(e);
    }
}
