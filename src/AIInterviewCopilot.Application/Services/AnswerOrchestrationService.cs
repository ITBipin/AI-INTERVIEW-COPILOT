using AIInterviewCopilot.Application.Interfaces;
using AIInterviewCopilot.Domain.Entities;
using AIInterviewCopilot.Domain.Enums;
using AIInterviewCopilot.Domain.Events;
using AIInterviewCopilot.Domain.Repositories;
using Microsoft.Extensions.Logging;

namespace AIInterviewCopilot.Application.Services;

public class AnswerOrchestrationService : IAnswerOrchestrationService
{
    private readonly IEnumerable<IAiProvider> _aiProviders;
    private readonly IRepository<InterviewSession> _sessionRepo;
    private readonly IRepository<InterviewQuestion> _questionRepo;
    private readonly IRepository<GeneratedAnswer> _answerRepo;
    private readonly IRepository<AppSetting> _settingsRepo;
    private readonly IRepository<Project> _projectRepo;
    private readonly IVectorStore _vectorStore;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IInternalEventBus _eventBus;
    private readonly ILogger<AnswerOrchestrationService> _logger;

    public AnswerOrchestrationService(
        IEnumerable<IAiProvider> aiProviders,
        IRepository<InterviewSession> sessionRepo,
        IRepository<InterviewQuestion> questionRepo,
        IRepository<GeneratedAnswer> answerRepo,
        IRepository<AppSetting> settingsRepo,
        IRepository<Project> projectRepo,
        IVectorStore vectorStore,
        IUnitOfWork unitOfWork,
        IInternalEventBus eventBus,
        ILogger<AnswerOrchestrationService> logger)
    {
        _aiProviders = aiProviders;
        _sessionRepo = sessionRepo;
        _questionRepo = questionRepo;
        _answerRepo = answerRepo;
        _settingsRepo = settingsRepo;
        _projectRepo = projectRepo;
        _vectorStore = vectorStore;
        _unitOfWork = unitOfWork;
        _eventBus = eventBus;
        _logger = logger;

        // Auto trigger answer generation when question is detected in live mode
        _eventBus.SubscribeAsync<QuestionDetectedEvent>(async e =>
        {
            try
            {
                await GenerateAnswerForQuestionAsync(e.SessionId, e.QuestionId, e.QuestionText);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to auto-generate answer for detected question: {Question}", e.QuestionText);
            }
        });
    }

    public async Task<GeneratedAnswer> GenerateAnswerForQuestionAsync(
        Guid sessionId,
        Guid questionId,
        string questionText,
        AnswerMode mode = AnswerMode.Technical,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Generating answer for question: {Question}", questionText);

        // 1. Get or create question entity in SQLite
        var question = await _questionRepo.GetByIdAsync(questionId, cancellationToken);
        if (question == null)
        {
            question = new InterviewQuestion
            {
                Id = questionId,
                InterviewSessionId = sessionId,
                QuestionText = questionText,
                Status = QuestionStatus.ContextRetrieval,
                CreatedAtUtc = DateTime.UtcNow
            };
            await _questionRepo.AddAsync(question, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        else
        {
            question.Status = QuestionStatus.ContextRetrieval;
            await _questionRepo.UpdateAsync(question, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        // 2. Retrieve session context (Resume, JD, Project)
        var session = await _sessionRepo.GetByIdAsync(sessionId, cancellationToken);
        string? resumeContext = session?.Resume?.ExtractedSkills;
        string? jdContext = session?.JobDescription?.RawText;

        // 3. Query RAG vector store for relevant project context
        var ragResults = await _vectorStore.SearchSimilarAsync(questionText, 3, cancellationToken);
        string projectRagContext = "";
        if (ragResults.Count > 0)
        {
            projectRagContext = string.Join("\n---\n", ragResults.Select(r => r.Chunk.Text));
        }
        else
        {
            // Fallback to active project if none in vector store
            var activeProject = (await _projectRepo.FindAsync(p => p.IsActive, cancellationToken)).FirstOrDefault();
            if (activeProject != null)
            {
                projectRagContext = $"Project: {activeProject.ProjectName} (Client: {activeProject.ClientName})\nRole: {activeProject.Role}\nTech: {activeProject.Technologies}\nContext: {activeProject.BusinessContext}\nScale: {activeProject.ScaleContext}";
            }
        }

        // 4. Resolve active AI Provider
        var defaultProviderSetting = (await _settingsRepo.FindAsync(s => s.Key == "AI:DefaultProvider", cancellationToken)).FirstOrDefault();
        var providerType = defaultProviderSetting?.Value == "AzureOpenAI" ? AiProviderType.AzureOpenAI : AiProviderType.OpenAI;
        var provider = _aiProviders.FirstOrDefault(p => p.ProviderType == providerType) ?? _aiProviders.First();

        _eventBus.Publish(new AnswerGenerationStartedEvent(sessionId, questionId, questionText, provider.ProviderType, DateTime.UtcNow));

        // 5. Invoke AI provider with token streaming
        var request = new AiCompletionRequest(
            Question: questionText,
            ResumeContext: resumeContext,
            JobDescriptionContext: jdContext,
            ProjectRagContext: projectRagContext,
            Mode: mode,
            Length: AnswerLength.Medium,
            Tone: AnswerTone.NaturalIndianEnglish);

        question.Status = QuestionStatus.AiGeneration;
        await _questionRepo.UpdateAsync(question, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var completion = await provider.GenerateAnswerAsync(request, token =>
        {
            _eventBus.Publish(new AnswerTokenStreamedEvent(sessionId, questionId, token));
        }, cancellationToken);

        // 6. Persist GeneratedAnswer in SQLite
        var answer = new GeneratedAnswer
        {
            InterviewQuestionId = questionId,
            Content = completion.FullAnswer,
            SummaryText = completion.Summary,
            CodeSnippet = completion.CodeSnippet,
            CodeLanguage = completion.CodeLanguage,
            MermaidDiagram = completion.MermaidDiagram,
            ProviderUsed = provider.ProviderType,
            Mode = mode,
            Length = request.Length,
            Tone = request.Tone,
            LatencyMs = completion.LatencyMs,
            PromptTokens = completion.PromptTokens,
            CompletionTokens = completion.CompletionTokens,
            CreatedAtUtc = DateTime.UtcNow
        };

        await _answerRepo.AddAsync(answer, cancellationToken);

        question.Status = QuestionStatus.AnswerReady;
        await _questionRepo.UpdateAsync(question, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _eventBus.Publish(new AnswerGeneratedEvent(sessionId, questionId, answer, DateTime.UtcNow));
        return answer;
    }

    public async Task<GeneratedAnswer> RegenerateAnswerAsync(
        Guid answerId,
        AnswerMode? newMode = null,
        CancellationToken cancellationToken = default)
    {
        var existing = await _answerRepo.GetByIdAsync(answerId, cancellationToken);
        if (existing == null) throw new InvalidOperationException($"Answer {answerId} not found.");

        var question = await _questionRepo.GetByIdAsync(existing.InterviewQuestionId, cancellationToken);
        if (question == null) throw new InvalidOperationException("Associated question not found.");

        var answer = await GenerateAnswerForQuestionAsync(
            question.InterviewSessionId,
            question.Id,
            question.QuestionText,
            newMode ?? existing.Mode,
            cancellationToken);

        answer.IsRegenerated = true;
        await _answerRepo.UpdateAsync(answer, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return answer;
    }
}

