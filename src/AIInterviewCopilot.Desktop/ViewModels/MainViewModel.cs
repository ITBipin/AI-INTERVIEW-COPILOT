using System.Windows.Input;

namespace AIInterviewCopilot.Desktop.ViewModels;

public class MainViewModel : ViewModelBase
{
    private ViewModelBase _currentViewModel;
    private string _currentViewTitle = "Dashboard";
    private bool _isDarkTheme = true;

    public MainViewModel(
        DashboardViewModel dashboardVm,
        LiveInterviewViewModel liveInterviewVm,
        ManualInterviewViewModel manualInterviewVm,
        ResumeManagerViewModel resumeManagerVm,
        JobDescriptionViewModel jobDescriptionVm,
        ProjectKnowledgeViewModel projectKnowledgeVm,
        CodingAssistantViewModel codingAssistantVm,
        ScreenAnalyzerViewModel screenAnalyzerVm,
        InterviewHistoryViewModel interviewHistoryVm,
        AiProviderSettingsViewModel aiProviderSettingsVm,
        AudioSettingsViewModel audioSettingsVm,
        GeneralSettingsViewModel generalSettingsVm)
    {
        DashboardVm = dashboardVm;
        LiveInterviewVm = liveInterviewVm;
        ManualInterviewVm = manualInterviewVm;
        ResumeManagerVm = resumeManagerVm;
        JobDescriptionVm = jobDescriptionVm;
        ProjectKnowledgeVm = projectKnowledgeVm;
        CodingAssistantVm = codingAssistantVm;
        ScreenAnalyzerVm = screenAnalyzerVm;
        InterviewHistoryVm = interviewHistoryVm;
        AiProviderSettingsVm = aiProviderSettingsVm;
        AudioSettingsVm = audioSettingsVm;
        GeneralSettingsVm = generalSettingsVm;

        _currentViewModel = dashboardVm;

        NavigateCommand = new RelayCommand(ExecuteNavigate);
        ToggleThemeCommand = new RelayCommand(ToggleTheme);
    }

    public DashboardViewModel DashboardVm { get; }
    public LiveInterviewViewModel LiveInterviewVm { get; }
    public ManualInterviewViewModel ManualInterviewVm { get; }
    public ResumeManagerViewModel ResumeManagerVm { get; }
    public JobDescriptionViewModel JobDescriptionVm { get; }
    public ProjectKnowledgeViewModel ProjectKnowledgeVm { get; }
    public CodingAssistantViewModel CodingAssistantVm { get; }
    public ScreenAnalyzerViewModel ScreenAnalyzerVm { get; }
    public InterviewHistoryViewModel InterviewHistoryVm { get; }
    public AiProviderSettingsViewModel AiProviderSettingsVm { get; }
    public AudioSettingsViewModel AudioSettingsVm { get; }
    public GeneralSettingsViewModel GeneralSettingsVm { get; }

    public ViewModelBase CurrentViewModel
    {
        get => _currentViewModel;
        set => SetProperty(ref _currentViewModel, value);
    }

    public string CurrentViewTitle
    {
        get => _currentViewTitle;
        set => SetProperty(ref _currentViewTitle, value);
    }

    public bool IsDarkTheme
    {
        get => _isDarkTheme;
        set => SetProperty(ref _isDarkTheme, value);
    }

    public ICommand NavigateCommand { get; }
    public ICommand ToggleThemeCommand { get; }

    private void ExecuteNavigate(object? parameter)
    {
        if (parameter is not string destination) return;

        switch (destination)
        {
            case "Dashboard":
                CurrentViewModel = DashboardVm;
                CurrentViewTitle = "Dashboard Overview";
                _ = DashboardVm.LoadMetricsAsync();
                break;
            case "LiveInterview":
                CurrentViewModel = LiveInterviewVm;
                CurrentViewTitle = "Live Interview Copilot";
                break;
            case "ManualInterview":
                CurrentViewModel = ManualInterviewVm;
                CurrentViewTitle = "Manual Interview Assistant";
                break;
            case "ResumeManager":
                CurrentViewModel = ResumeManagerVm;
                CurrentViewTitle = "Resume Intelligence";
                _ = ResumeManagerVm.LoadResumesAsync();
                break;
            case "JobDescription":
                CurrentViewModel = JobDescriptionVm;
                CurrentViewTitle = "Job Description Intelligence";
                _ = JobDescriptionVm.LoadJdsAsync();
                break;
            case "ProjectKnowledge":
                CurrentViewModel = ProjectKnowledgeVm;
                CurrentViewTitle = "Project Knowledge & RAG Profile";
                _ = ProjectKnowledgeVm.LoadProjectsAsync();
                break;
            case "CodingAssistant":
                CurrentViewModel = CodingAssistantVm;
                CurrentViewTitle = "Coding & Algorithm Assistant";
                break;
            case "ScreenAnalyzer":
                CurrentViewModel = ScreenAnalyzerVm;
                CurrentViewTitle = "Screen Intelligence & Vision";
                break;
            case "InterviewHistory":
                CurrentViewModel = InterviewHistoryVm;
                CurrentViewTitle = "Interview Session History";
                _ = InterviewHistoryVm.LoadHistoryAsync();
                break;
            case "AiProviderSettings":
                CurrentViewModel = AiProviderSettingsVm;
                CurrentViewTitle = "AI Provider Configuration";
                _ = AiProviderSettingsVm.LoadSettingsAsync();
                break;
            case "AudioSettings":
                CurrentViewModel = AudioSettingsVm;
                CurrentViewTitle = "WASAPI Audio & Microphone Configuration";
                break;
            case "GeneralSettings":
                CurrentViewModel = GeneralSettingsVm;
                CurrentViewTitle = "Preferences & Hotkeys";
                _ = GeneralSettingsVm.LoadGeneralSettingsAsync();
                break;
        }
    }

    public void ToggleTheme()
    {
        IsDarkTheme = !IsDarkTheme;
        var themeUri = IsDarkTheme
            ? new Uri("Styles/DarkTheme.xaml", UriKind.Relative)
            : new Uri("Styles/LightTheme.xaml", UriKind.Relative);

        var existingTheme = App.Current?.Resources.MergedDictionaries
            .FirstOrDefault(d => d.Source != null && (d.Source.OriginalString.Contains("DarkTheme") || d.Source.OriginalString.Contains("LightTheme")));

        if (existingTheme != null)
        {
            App.Current?.Resources.MergedDictionaries.Remove(existingTheme);
        }
        App.Current?.Resources.MergedDictionaries.Insert(0, new System.Windows.ResourceDictionary { Source = themeUri });
    }
}

