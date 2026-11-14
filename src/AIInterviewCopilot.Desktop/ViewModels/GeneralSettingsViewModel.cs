using System.Collections.ObjectModel;
using System.Windows.Input;
using AIInterviewCopilot.Domain.Entities;
using AIInterviewCopilot.Domain.Enums;
using AIInterviewCopilot.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AIInterviewCopilot.Desktop.ViewModels;

public class GeneralSettingsViewModel : ViewModelBase
{
    private readonly AppDbContext _context;
    private string _selectedTheme = "Dark";
    private double _pauseThreshold = 2.5;
    private AnswerLength _defaultAnswerLength = AnswerLength.Medium;
    private AnswerTone _defaultAnswerTone = AnswerTone.NaturalIndianEnglish;
    private double _overlayOpacity = 0.92;
    private string _statusMessage = "";

    public GeneralSettingsViewModel(AppDbContext context)
    {
        _context = context;
        Hotkeys = new ObservableCollection<HotkeyConfig>();

        SaveGeneralSettingsCommand = new AsyncRelayCommand(SaveGeneralSettingsAsync);
        LoadGeneralSettingsCommand = new AsyncRelayCommand(LoadGeneralSettingsAsync);
        ClearAllHistoryCommand = new AsyncRelayCommand(ClearAllHistoryAsync);
    }

    public ObservableCollection<HotkeyConfig> Hotkeys { get; }

    public string SelectedTheme
    {
        get => _selectedTheme;
        set => SetProperty(ref _selectedTheme, value);
    }

    public double PauseThreshold
    {
        get => _pauseThreshold;
        set => SetProperty(ref _pauseThreshold, value);
    }

    public AnswerLength DefaultAnswerLength
    {
        get => _defaultAnswerLength;
        set => SetProperty(ref _defaultAnswerLength, value);
    }

    public AnswerTone DefaultAnswerTone
    {
        get => _defaultAnswerTone;
        set => SetProperty(ref _defaultAnswerTone, value);
    }

    public double OverlayOpacity
    {
        get => _overlayOpacity;
        set => SetProperty(ref _overlayOpacity, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    public ICommand SaveGeneralSettingsCommand { get; }
    public ICommand LoadGeneralSettingsCommand { get; }
    public ICommand ClearAllHistoryCommand { get; }

    public async Task LoadGeneralSettingsAsync()
    {
        var settings = await _context.AppSettings.ToListAsync();
        foreach (var s in settings)
        {
            switch (s.Key)
            {
                case "UI:Theme":
                    SelectedTheme = s.Value;
                    break;
                case "Interview:PauseThresholdSeconds":
                    if (double.TryParse(s.Value, out var pt)) PauseThreshold = pt;
                    break;
                case "Interview:AnswerLength":
                    if (Enum.TryParse<AnswerLength>(s.Value, out var al)) DefaultAnswerLength = al;
                    break;
                case "Interview:AnswerTone":
                    if (Enum.TryParse<AnswerTone>(s.Value, out var at)) DefaultAnswerTone = at;
                    break;
                case "UI:OverlayOpacity":
                    if (double.TryParse(s.Value, out var op)) OverlayOpacity = op;
                    break;
            }
        }

        var hotkeys = await _context.Hotkeys.ToListAsync();
        Hotkeys.Clear();
        foreach (var h in hotkeys)
        {
            Hotkeys.Add(h);
        }
    }

    public async Task SaveGeneralSettingsAsync()
    {
        await UpdateSetting("UI:Theme", SelectedTheme);
        await UpdateSetting("Interview:PauseThresholdSeconds", PauseThreshold.ToString("F1"));
        await UpdateSetting("Interview:AnswerLength", DefaultAnswerLength.ToString());
        await UpdateSetting("Interview:AnswerTone", DefaultAnswerTone.ToString());
        await UpdateSetting("UI:OverlayOpacity", OverlayOpacity.ToString("F2"));

        await _context.SaveChangesAsync();
        StatusMessage = "Preferences updated.";
    }

    public async Task ClearAllHistoryAsync()
    {
        _context.InterviewSessions.RemoveRange(_context.InterviewSessions);
        await _context.SaveChangesAsync();
        StatusMessage = "All interview records and transcripts permanently cleared.";
    }

    private async Task UpdateSetting(string key, string value)
    {
        var item = await _context.AppSettings.FirstOrDefaultAsync(s => s.Key == key);
        if (item != null) item.Value = value;
        else _context.AppSettings.Add(new Domain.Entities.AppSetting { Key = key, Value = value, Category = "General" });
    }
}

