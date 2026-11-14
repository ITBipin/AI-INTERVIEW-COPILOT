using System.Collections.ObjectModel;
using System.IO;
using System.Text.Json;
using System.Windows.Input;
using AIInterviewCopilot.Domain.Entities;
using AIInterviewCopilot.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AIInterviewCopilot.Desktop.ViewModels;

public class InterviewHistoryViewModel : ViewModelBase
{
    private readonly AppDbContext _context;
    private string _searchFilter = "";
    private InterviewSession? _selectedSession;
    private string _exportStatus = "";

    public InterviewHistoryViewModel(AppDbContext context)
    {
        _context = context;
        Sessions = new ObservableCollection<InterviewSession>();
        FilteredSessions = new ObservableCollection<InterviewSession>();

        LoadHistoryCommand = new AsyncRelayCommand(LoadHistoryAsync);
        ExportTxtCommand = new AsyncRelayCommand(ExportTxtAsync);
        ExportJsonCommand = new AsyncRelayCommand(ExportJsonAsync);
        DeleteSessionCommand = new AsyncRelayCommand(DeleteSessionAsync);
    }

    public ObservableCollection<InterviewSession> Sessions { get; }
    public ObservableCollection<InterviewSession> FilteredSessions { get; }

    public string SearchFilter
    {
        get => _searchFilter;
        set
        {
            if (SetProperty(ref _searchFilter, value))
            {
                ApplyFilter();
            }
        }
    }

    public InterviewSession? SelectedSession
    {
        get => _selectedSession;
        set => SetProperty(ref _selectedSession, value);
    }

    public string ExportStatus
    {
        get => _exportStatus;
        set => SetProperty(ref _exportStatus, value);
    }

    public ICommand LoadHistoryCommand { get; }
    public ICommand ExportTxtCommand { get; }
    public ICommand ExportJsonCommand { get; }
    public ICommand DeleteSessionCommand { get; }

    public async Task LoadHistoryAsync()
    {
        var list = await _context.InterviewSessions
            .Include(s => s.Questions)
                .ThenInclude(q => q.Answers)
            .OrderByDescending(s => s.CreatedAtUtc)
            .ToListAsync();

        Sessions.Clear();
        foreach (var s in list)
        {
            Sessions.Add(s);
        }
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        FilteredSessions.Clear();
        var query = Sessions.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(SearchFilter))
        {
            var filter = SearchFilter.Trim().ToLowerInvariant();
            query = query.Where(s =>
                s.CompanyName.ToLowerInvariant().Contains(filter) ||
                s.JobTitle.ToLowerInvariant().Contains(filter) ||
                s.Notes.ToLowerInvariant().Contains(filter));
        }

        foreach (var s in query)
        {
            FilteredSessions.Add(s);
        }
    }

    public async Task ExportTxtAsync()
    {
        if (SelectedSession == null) return;
        var appData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AIInterviewCopilot", "Exports");
        Directory.CreateDirectory(appData);
        var path = Path.Combine(appData, $"Interview_{SelectedSession.CompanyName}_{DateTime.UtcNow:yyyyMMdd_HHmmss}.txt");

        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"Company: {SelectedSession.CompanyName}");
        sb.AppendLine($"Role: {SelectedSession.JobTitle}");
        sb.AppendLine($"Date: {SelectedSession.CreatedAtUtc:u}");
        sb.AppendLine("----------------------------------------------");
        foreach (var q in SelectedSession.Questions)
        {
            sb.AppendLine($"Q: {q.QuestionText}");
            foreach (var a in q.Answers)
            {
                sb.AppendLine($"A: {a.Content}");
            }
            sb.AppendLine();
        }

        await File.WriteAllTextAsync(path, sb.ToString());
        ExportStatus = $"Exported to {path}";
    }

    public async Task ExportJsonAsync()
    {
        if (SelectedSession == null) return;
        var appData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AIInterviewCopilot", "Exports");
        Directory.CreateDirectory(appData);
        var path = Path.Combine(appData, $"Interview_{SelectedSession.CompanyName}_{DateTime.UtcNow:yyyyMMdd_HHmmss}.json");

        var json = JsonSerializer.Serialize(SelectedSession, new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(path, json);
        ExportStatus = $"Exported JSON to {path}";
    }

    public async Task DeleteSessionAsync()
    {
        if (SelectedSession == null) return;
        _context.InterviewSessions.Remove(SelectedSession);
        await _context.SaveChangesAsync();
        await LoadHistoryAsync();
        ExportStatus = "Session deleted.";
    }
}
