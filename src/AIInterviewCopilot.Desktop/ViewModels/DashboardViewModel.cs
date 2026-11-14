using System.Collections.ObjectModel;
using System.Windows.Input;
using AIInterviewCopilot.Domain.Entities;
using AIInterviewCopilot.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AIInterviewCopilot.Desktop.ViewModels;

public class DashboardViewModel : ViewModelBase
{
    private readonly AppDbContext _context;
    private int _totalInterviews;
    private int _totalQuestions;
    private int _generatedAnswers;
    private string _averageResponseTime = "1.8s";
    private string _activeAiProvider = "OpenAI (gpt-4o)";
    private string _audioStatus = "System: Active | Mic: Ready";
    private string _currentSessionStatus = "No active session";
    private bool _isLoading;

    public DashboardViewModel(AppDbContext context)
    {
        _context = context;
        RefreshCommand = new AsyncRelayCommand(LoadMetricsAsync);
        RecentSessions = new ObservableCollection<InterviewSession>();
    }

    public int TotalInterviews
    {
        get => _totalInterviews;
        set => SetProperty(ref _totalInterviews, value);
    }

    public int TotalQuestions
    {
        get => _totalQuestions;
        set => SetProperty(ref _totalQuestions, value);
    }

    public int GeneratedAnswers
    {
        get => _generatedAnswers;
        set => SetProperty(ref _generatedAnswers, value);
    }

    public string AverageResponseTime
    {
        get => _averageResponseTime;
        set => SetProperty(ref _averageResponseTime, value);
    }

    public string ActiveAiProvider
    {
        get => _activeAiProvider;
        set => SetProperty(ref _activeAiProvider, value);
    }

    public string AudioStatus
    {
        get => _audioStatus;
        set => SetProperty(ref _audioStatus, value);
    }

    public string CurrentSessionStatus
    {
        get => _currentSessionStatus;
        set => SetProperty(ref _currentSessionStatus, value);
    }

    public bool IsLoading
    {
        get => _isLoading;
        set => SetProperty(ref _isLoading, value);
    }

    public ObservableCollection<InterviewSession> RecentSessions { get; }

    public ICommand RefreshCommand { get; }

    public async Task LoadMetricsAsync()
    {
        IsLoading = true;
        try
        {
            TotalInterviews = await _context.InterviewSessions.CountAsync();
            TotalQuestions = await _context.InterviewQuestions.CountAsync();
            GeneratedAnswers = await _context.GeneratedAnswers.CountAsync();

            var avgLatency = await _context.GeneratedAnswers
                .Where(a => a.LatencyMs > 0)
                .Select(a => (double?)a.LatencyMs)
                .AverageAsync();

            AverageResponseTime = avgLatency.HasValue ? $"{avgLatency.Value / 1000.0:F1}s" : "1.8s";

            var providerSetting = await _context.AppSettings
                .FirstOrDefaultAsync(s => s.Key == "AI:DefaultProvider");
            var modelSetting = await _context.AppSettings
                .FirstOrDefaultAsync(s => s.Key == "AI:OpenAI:Model");

            ActiveAiProvider = $"{providerSetting?.Value ?? "OpenAI"} ({modelSetting?.Value ?? "gpt-4o"})";

            var activeSession = await _context.InterviewSessions
                .FirstOrDefaultAsync(s => s.IsActive);

            CurrentSessionStatus = activeSession != null 
                ? $"Live: {activeSession.CompanyName} ({activeSession.JobTitle})" 
                : "Idle - No active session";

            var recent = await _context.InterviewSessions
                .OrderByDescending(s => s.CreatedAtUtc)
                .Take(5)
                .ToListAsync();

            RecentSessions.Clear();
            foreach (var s in recent)
            {
                RecentSessions.Add(s);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to load dashboard metrics: {ex.Message}");
        }
        finally
        {
            IsLoading = false;
        }
    }
}

