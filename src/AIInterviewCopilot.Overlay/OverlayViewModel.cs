using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using AIInterviewCopilot.Application.Interfaces;
using AIInterviewCopilot.Domain.Events;

namespace AIInterviewCopilot.Overlay;

public class OverlayViewModel : INotifyPropertyChanged
{
    private readonly IInternalEventBus _eventBus;
    private string _currentQuestion = "Waiting for interviewer question...";
    private string _currentAnswer = "Answers will stream here in real-time during your interview.";
    private string _codeSnippet = "";
    private string _diagram = "";
    private double _opacity = 0.92;
    private bool _isCompact;
    private bool _isGenerating;
    private string _status = "Ready";

    public event PropertyChangedEventHandler? PropertyChanged;

    public OverlayViewModel(IInternalEventBus eventBus)
    {
        _eventBus = eventBus;

        CopyCommand = new RelayCommand(CopyAnswer);
        ClearCommand = new RelayCommand(ClearAnswer);
        ToggleCompactCommand = new RelayCommand(ToggleCompact);

        // Subscribe to real-time events
        _eventBus.Subscribe<QuestionDetectedEvent>(e =>
        {
            AppDispatcher(() =>
            {
                CurrentQuestion = e.QuestionText;
                CurrentAnswer = "";
                CodeSnippet = "";
                Diagram = "";
                IsGenerating = true;
                Status = "Synthesizing answer...";
            });
        });

        _eventBus.Subscribe<AnswerTokenStreamedEvent>(e =>
        {
            AppDispatcher(() =>
            {
                CurrentAnswer += e.Token;
            });
        });

        _eventBus.Subscribe<AnswerGeneratedEvent>(e =>
        {
            AppDispatcher(() =>
            {
                CurrentAnswer = e.Answer.Content;
                CodeSnippet = e.Answer.CodeSnippet;
                Diagram = e.Answer.MermaidDiagram;
                IsGenerating = false;
                Status = $"Ready ({e.Answer.LatencyMs}ms)";
            });
        });
    }

    public string CurrentQuestion
    {
        get => _currentQuestion;
        set => SetProperty(ref _currentQuestion, value);
    }

    public string CurrentAnswer
    {
        get => _currentAnswer;
        set => SetProperty(ref _currentAnswer, value);
    }

    public string CodeSnippet
    {
        get => _codeSnippet;
        set => SetProperty(ref _codeSnippet, value);
    }

    public string Diagram
    {
        get => _diagram;
        set => SetProperty(ref _diagram, value);
    }

    public double Opacity
    {
        get => _opacity;
        set => SetProperty(ref _opacity, value);
    }

    public bool IsCompact
    {
        get => _isCompact;
        set => SetProperty(ref _isCompact, value);
    }

    public bool IsGenerating
    {
        get => _isGenerating;
        set => SetProperty(ref _isGenerating, value);
    }

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    public ICommand CopyCommand { get; }
    public ICommand ClearCommand { get; }
    public ICommand ToggleCompactCommand { get; }

    private void CopyAnswer()
    {
        if (!string.IsNullOrWhiteSpace(CurrentAnswer))
        {
            Clipboard.SetText(CurrentAnswer);
            Status = "Answer copied to clipboard!";
        }
    }

    private void ClearAnswer()
    {
        CurrentQuestion = "Waiting for interviewer question...";
        CurrentAnswer = "";
        CodeSnippet = "";
        Diagram = "";
        Status = "Cleared";
    }

    private void ToggleCompact()
    {
        IsCompact = !IsCompact;
    }

    private void AppDispatcher(Action action)
    {
        if (System.Windows.Application.Current != null)
        {
            System.Windows.Application.Current.Dispatcher.Invoke(action);
        }
        else
        {
            action();
        }
    }

    protected bool SetProperty<T>(ref T storage, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(storage, value)) return false;
        storage = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        return true;
    }

    private sealed class RelayCommand : ICommand
    {
        private readonly Action _action;
        public RelayCommand(Action action) => _action = action;
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) => _action();
        public event EventHandler? CanExecuteChanged { add { } remove { } }
    }
}

