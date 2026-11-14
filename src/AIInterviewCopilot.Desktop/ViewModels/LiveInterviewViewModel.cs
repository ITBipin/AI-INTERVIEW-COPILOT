using System.Collections.ObjectModel;
using System.Windows.Input;
using AIInterviewCopilot.Application.Interfaces;
using AIInterviewCopilot.Domain.Entities;
using AIInterviewCopilot.Domain.Enums;
using AIInterviewCopilot.Domain.Events;
using AIInterviewCopilot.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AIInterviewCopilot.Desktop.ViewModels;

public class LiveInterviewViewModel : ViewModelBase
{
    private readonly AppDbContext _context;
    private readonly IInternalEventBus _eventBus;
    private string _companyName = "Contoso Technologies";
    private string _jobTitle = "Lead .NET Architect";
    private bool _isSessionActive;
    private bool _isMicrophoneEnabled;
    private string _currentStatus = "Ready to start live session";
    private string _latestQuestion = "";
    private string _latestAnswer = "";
    private string _latestCodeSnippet = "";
    private string _latestMermaidDiagram = "";
    private InterviewSession? _activeSession;

    public LiveInterviewViewModel(AppDbContext context, IInternalEventBus eventBus)
    {
        _context = context;
        _eventBus = eventBus;

        TranscriptItems = new ObservableCollection<TranscriptSegment>();
        Questions = new ObservableCollection<InterviewQuestion>();

        StartSessionCommand = new AsyncRelayCommand(StartSessionAsync, () => !IsSessionActive);
        StopSessionCommand = new AsyncRelayCommand(StopSessionAsync, () => IsSessionActive);
        ToggleMicrophoneCommand = new RelayCommand(ToggleMicrophone);

        // Listen for internal events
        _eventBus.Subscribe<TranscriptReceivedEvent>(OnTranscriptReceived);
        _eventBus.Subscribe<QuestionDetectedEvent>(OnQuestionDetected);
        _eventBus.Subscribe<AnswerTokenStreamedEvent>(OnAnswerTokenStreamed);
        _eventBus.Subscribe<AnswerGeneratedEvent>(OnAnswerGenerated);
    }

    public string CompanyName
    {
        get => _companyName;
        set => SetProperty(ref _companyName, value);
    }

    public string JobTitle
    {
        get => _jobTitle;
        set => SetProperty(ref _jobTitle, value);
    }

    public bool IsSessionActive
    {
        get => _isSessionActive;
        set
        {
            if (SetProperty(ref _isSessionActive, value))
            {
                OnPropertyChanged(nameof(SessionActionText));
            }
        }
    }

    public bool IsMicrophoneEnabled
    {
        get => _isMicrophoneEnabled;
        set => SetProperty(ref _isMicrophoneEnabled, value);
    }

    public string CurrentStatus
    {
        get => _currentStatus;
        set => SetProperty(ref _currentStatus, value);
    }

    public string LatestQuestion
    {
        get => _latestQuestion;
        set => SetProperty(ref _latestQuestion, value);
    }

    public string LatestAnswer
    {
        get => _latestAnswer;
        set => SetProperty(ref _latestAnswer, value);
    }

    public string LatestCodeSnippet
    {
        get => _latestCodeSnippet;
        set => SetProperty(ref _latestCodeSnippet, value);
    }

    public string LatestMermaidDiagram
    {
        get => _latestMermaidDiagram;
        set => SetProperty(ref _latestMermaidDiagram, value);
    }

    public string SessionActionText => IsSessionActive ? "Stop Session (Ctrl+Shift+S)" : "Start Live Session (Ctrl+Shift+S)";

    public ObservableCollection<TranscriptSegment> TranscriptItems { get; }
    public ObservableCollection<InterviewQuestion> Questions { get; }

    public ICommand StartSessionCommand { get; }
    public ICommand StopSessionCommand { get; }
    public ICommand ToggleMicrophoneCommand { get; }

    public async Task StartSessionAsync()
    {
        var session = new InterviewSession
        {
            CompanyName = CompanyName,
            JobTitle = JobTitle,
            Mode = SessionMode.Live,
            StartedAtUtc = DateTime.UtcNow,
            IsActive = true
        };

        _context.InterviewSessions.Add(session);
        await _context.SaveChangesAsync();
        _activeSession = session;
        IsSessionActive = true;
        CurrentStatus = $"Live Interview active: {CompanyName} - {JobTitle}";

        _eventBus.Publish(new SessionStartedEvent(session.Id, SessionMode.Live, DateTime.UtcNow));
    }

    public async Task StopSessionAsync()
    {
        if (_activeSession != null)
        {
            _activeSession.IsActive = false;
            _activeSession.EndedAtUtc = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            _eventBus.Publish(new SessionStoppedEvent(_activeSession.Id, DateTime.UtcNow));
            _activeSession = null;
        }

        IsSessionActive = false;
        CurrentStatus = "Session stopped and saved.";
    }

    private void ToggleMicrophone()
    {
        IsMicrophoneEnabled = !IsMicrophoneEnabled;
    }

    private void OnTranscriptReceived(TranscriptReceivedEvent e)
    {
        App.Current?.Dispatcher.Invoke(() =>
        {
            TranscriptItems.Insert(0, new TranscriptSegment
            {
                SourceType = e.Source,
                SpeakerLabel = e.SpeakerLabel,
                Text = e.Text,
                IsFinal = e.IsFinal,
                TimestampUtc = e.TimestampUtc
            });
        });
    }

    private void OnQuestionDetected(QuestionDetectedEvent e)
    {
        App.Current?.Dispatcher.Invoke(() =>
        {
            LatestQuestion = e.QuestionText;
            CurrentStatus = "Question detected. Generating AI answer...";
            Questions.Insert(0, new InterviewQuestion
            {
                QuestionText = e.QuestionText,
                IsFollowUp = e.IsFollowUp,
                SequenceNumber = e.SequenceNumber,
                Status = QuestionStatus.AiGeneration
            });
        });
    }

    private void OnAnswerTokenStreamed(AnswerTokenStreamedEvent e)
    {
        App.Current?.Dispatcher.Invoke(() =>
        {
            LatestAnswer += e.Token;
        });
    }

    private void OnAnswerGenerated(AnswerGeneratedEvent e)
    {
        App.Current?.Dispatcher.Invoke(() =>
        {
            LatestAnswer = e.Answer.Content;
            LatestCodeSnippet = e.Answer.CodeSnippet;
            LatestMermaidDiagram = e.Answer.MermaidDiagram;
            CurrentStatus = $"Answer ready ({e.Answer.LatencyMs}ms).";
        });
    }
}

