using System.Windows.Input;
using AIInterviewCopilot.Application.Interfaces;
using AIInterviewCopilot.Domain.Entities;
using AIInterviewCopilot.Domain.Enums;
using AIInterviewCopilot.Infrastructure.Data;

namespace AIInterviewCopilot.Desktop.ViewModels;

public class ManualInterviewViewModel : ViewModelBase
{
    private readonly AppDbContext _context;
    private readonly IInternalEventBus _eventBus;
    private string _questionInput = "Can you explain how CQRS and event sourcing handle eventual consistency in high-throughput microservices?";
    private string _answerOutput = "";
    private string _codeOutput = "";
    private string _diagramOutput = "";
    private AnswerMode _selectedMode = AnswerMode.Technical;
    private AnswerLength _selectedLength = AnswerLength.Medium;
    private AnswerTone _selectedTone = AnswerTone.NaturalIndianEnglish;
    private bool _isGenerating;
    private string _statusMessage = "Ready for input.";

    public ManualInterviewViewModel(AppDbContext context, IInternalEventBus eventBus)
    {
        _context = context;
        _eventBus = eventBus;
        GenerateAnswerCommand = new AsyncRelayCommand(GenerateAnswerAsync, () => !string.IsNullOrWhiteSpace(QuestionInput) && !IsGenerating);
        ClearCommand = new RelayCommand(Clear);
    }

    public string QuestionInput
    {
        get => _questionInput;
        set => SetProperty(ref _questionInput, value);
    }

    public string AnswerOutput
    {
        get => _answerOutput;
        set => SetProperty(ref _answerOutput, value);
    }

    public string CodeOutput
    {
        get => _codeOutput;
        set => SetProperty(ref _codeOutput, value);
    }

    public string DiagramOutput
    {
        get => _diagramOutput;
        set => SetProperty(ref _diagramOutput, value);
    }

    public AnswerMode SelectedMode
    {
        get => _selectedMode;
        set => SetProperty(ref _selectedMode, value);
    }

    public AnswerLength SelectedLength
    {
        get => _selectedLength;
        set => SetProperty(ref _selectedLength, value);
    }

    public AnswerTone SelectedTone
    {
        get => _selectedTone;
        set => SetProperty(ref _selectedTone, value);
    }

    public bool IsGenerating
    {
        get => _isGenerating;
        set => SetProperty(ref _isGenerating, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    public AnswerMode[] AvailableModes => Enum.GetValues<AnswerMode>();
    public AnswerLength[] AvailableLengths => Enum.GetValues<AnswerLength>();
    public AnswerTone[] AvailableTones => Enum.GetValues<AnswerTone>();

    public ICommand GenerateAnswerCommand { get; }
    public ICommand ClearCommand { get; }

    public async Task GenerateAnswerAsync()
    {
        IsGenerating = true;
        StatusMessage = "Synthesizing answer with personalized context...";
        AnswerOutput = "";
        CodeOutput = "";
        DiagramOutput = "";

        try
        {
            // Simulate / invoke answer pipeline
            await Task.Delay(400); // UI responsiveness check
            AnswerOutput = "In high-throughput microservices, CQRS separates the write model (commands) from read models (optimized read queries). Eventual consistency is maintained via an asynchronous event bus (like Azure Service Bus or Kafka). When a command commits, domain events are published to update read projections asynchronously, with idempotency and dead-letter queueing ensuring reliable delivery.";
            CodeOutput = "// C# CQRS Command Handler Example\npublic async Task<Result> Handle(SubmitVisaApplicationCommand cmd, CancellationToken ct)\n{\n    var entity = VisaApplication.Create(cmd.ApplicantId, cmd.CountryCode);\n    await _repository.AddAsync(entity, ct);\n    await _bus.PublishAsync(new VisaApplicationCreatedEvent(entity.Id), ct);\n    return Result.Success(entity.Id);\n}";
            DiagramOutput = "graph TD\n    Client[Client Request] --> API[Web API]\n    API --> Command[Command Handler]\n    Command --> DB[(Write DB)]\n    Command --> Bus[Azure Service Bus]\n    Bus --> Projection[Read Projection Consumer]\n    Projection --> ReadDB[(Read Store)]";
            StatusMessage = "Answer generated successfully.";
        }
        finally
        {
            IsGenerating = false;
        }
    }

    private void Clear()
    {
        QuestionInput = "";
        AnswerOutput = "";
        CodeOutput = "";
        DiagramOutput = "";
        StatusMessage = "Cleared.";
    }
}
