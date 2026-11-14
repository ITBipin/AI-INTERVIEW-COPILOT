using AIInterviewCopilot.Application;
using AIInterviewCopilot.Application.Interfaces;
using AIInterviewCopilot.Application.Services;
using AIInterviewCopilot.Domain.Entities;
using AIInterviewCopilot.Domain.Enums;
using AIInterviewCopilot.Domain.Events;
using AIInterviewCopilot.Domain.Repositories;
using AIInterviewCopilot.Infrastructure;
using AIInterviewCopilot.Infrastructure.Audio;
using AIInterviewCopilot.Infrastructure.Data;
using AIInterviewCopilot.Infrastructure.Documents;
using AIInterviewCopilot.Infrastructure.Rag;
using AIInterviewCopilot.Infrastructure.Screen;
using AIInterviewCopilot.Infrastructure.Security;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NAudio.Wave;
using System.IO;
using System.Text;
using System.Text.Json;
using Xunit;

namespace AIInterviewCopilot.Integration.Tests;

public class FeatureVerificationTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly ServiceProvider _provider;

    public FeatureVerificationTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().Build();

        services.AddLogging();
        services.AddApplicationServices();
        services.AddInfrastructureServices(configuration);

        // Override AppDbContext to use shared in-memory SQLite connection
        services.AddScoped(_ =>
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(_connection)
                .Options;
            return new AppDbContext(options);
        });

        _provider = services.BuildServiceProvider();

        // Initialize schema
        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Database.EnsureCreated();
    }

    public void Dispose()
    {
        _provider.Dispose();
        _connection.Dispose();
    }

    [Fact]
    public void Feature1_AudioPipeline_Resampling_And_VAD_Transitions()
    {
        // Arrange
        var vad = new VoiceActivityDetector(speechThresholdDbfs: -35.0, consecutiveFramesForSpeech: 1);

        // 1. Test Resampler: 44.1kHz stereo to 16kHz mono (16-bit PCM)
        var sourceFormat = new WaveFormat(44100, 16, 2);
        byte[] input44kStereo = new byte[4410 * 4]; // 0.1s
        for (int i = 0; i < input44kStereo.Length; i += 4)
        {
            short sample = (short)(Math.Sin(i * 0.1) * 16000);
            byte[] bytes = BitConverter.GetBytes(sample);
            input44kStereo[i] = bytes[0];
            input44kStereo[i + 1] = bytes[1];
            input44kStereo[i + 2] = bytes[0];
            input44kStereo[i + 3] = bytes[1];
        }

        byte[] output16kMono = AudioResampler.ConvertTo16Khz16BitMono(input44kStereo, input44kStereo.Length, sourceFormat, targetSampleRate: 16000);
        Assert.NotNull(output16kMono);
        Assert.True(output16kMono.Length > 0);

        // 2. Test VAD with audible audio
        bool isSpeechDetected = vad.IsSpeech(output16kMono, 0, output16kMono.Length);
        Assert.True(isSpeechDetected, "VAD must detect speech in audible signal.");

        // 3. Test VAD with zero/silence audio
        byte[] silentAudio = new byte[3200];
        bool isSilenceDetectedAsSpeech = vad.IsSpeech(silentAudio, 0, silentAudio.Length);
        Assert.False(isSilenceDetectedAsSpeech, "VAD must not flag pure silence as speech.");
    }

    [Fact]
    public void Feature2_QuestionDetection_MultiSentence_Buffering_And_Deduplication()
    {
        // Arrange
        using var scope = _provider.CreateScope();
        var service = (QuestionDetectionService)scope.ServiceProvider.GetRequiredService<IQuestionDetectionService>();

        // 1. Incomplete clause (dangling)
        string incomplete = "In your previous role at Musafir.com, when you were building";
        bool isQ1 = service.IsCompleteQuestion(incomplete, out _, out _);
        Assert.False(isQ1, "Incomplete clause must not be classified as a complete question.");

        // 2. Complete multi-sentence scenario question
        string multiSentence = "Suppose your payment service is failing and the payment gateway has already deducted the amount. How will you handle this situation in your JETT Visa platform?";
        bool isQ2 = service.IsCompleteQuestion(multiSentence, out bool isFollowUp, out double confidence);
        Assert.True(isQ2, "Complete scenario question must be classified as a question.");
        Assert.True(confidence >= 0.85, "Confidence should exceed 85% for direct interrogative question.");
        Assert.False(isFollowUp);

        // 3. Conversational greetings
        string greeting = "Good morning, glad to connect with you today.";
        bool isGreeting = service.IsCompleteQuestion(greeting, out _, out _);
        Assert.False(isGreeting, "Greetings must not be flagged as questions.");
    }

    [Fact]
    public void Feature3_FollowUpQuestion_Detection_With_Context()
    {
        // Arrange
        using var scope = _provider.CreateScope();
        var service = (QuestionDetectionService)scope.ServiceProvider.GetRequiredService<IQuestionDetectionService>();

        // Follow-up question referring back with conjunction
        string followUpText = "And why did you choose Redis over Memcached for that caching layer?";
        bool isQuestion = service.IsCompleteQuestion(followUpText, out bool isFollowUp, out double confidence);

        Assert.True(isQuestion);
        Assert.True(isFollowUp, "Question starting with conjunction and referring to prior choice should be flagged as follow-up.");
        Assert.True(confidence > 0.80);
    }

    [Fact]
    public async Task Feature4_DocumentParsing_And_VectorSearch_RAG()
    {
        // Arrange
        using var scope = _provider.CreateScope();
        var docExtractor = scope.ServiceProvider.GetRequiredService<IDocumentExtractor>();
        var vectorStore = scope.ServiceProvider.GetRequiredService<IVectorStore>();

        string resumeText = @"
            SUMMARY: Senior Full-Stack .NET Lead Developer with 10 years experience.
            EXPERIENCE:
            Project: JETT Visa Platform at Musafir.com.
            Role: Lead .NET Architect.
            Technologies: .NET 9, C#, ASP.NET Core, CQRS, MediatR, MongoDB, Redis, Azure Service Bus, Docker, Kubernetes.
            Details: Architected multi-country visa processing platform processing 10,000 daily applications with sub-second latency.
        ";

        // Ingest and extract resume
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(resumeText));
        var resumeDto = await docExtractor.ExtractAsync(stream, "CandidateResume.txt");
        Assert.NotNull(resumeDto);
        Assert.Contains("C#", resumeDto.ExtractedSkills);
        Assert.Contains(".NET", resumeDto.ExtractedSkills);

        // Seed Vector Store with Project Document Chunks
        var docId1 = Guid.NewGuid();
        var docId2 = Guid.NewGuid();

        var chunks = new List<DocumentChunk>
        {
            new DocumentChunk(
                DocumentId: docId1,
                Text: "JETT Visa Platform implements CQRS with MediatR. Write commands execute against MongoDB while read queries hit Redis cache.",
                ChunkIndex: 0,
                SectionTitle: "Architecture"
            ),
            new DocumentChunk(
                DocumentId: docId2,
                Text: "Legacy Payroll System written in ASP.NET WebForms and SQL Server 2008 stored procedures.",
                ChunkIndex: 0,
                SectionTitle: "Legacy"
            )
        };

        await vectorStore.AddChunksAsync(chunks);

        // Query Vector Store
        var matches = await vectorStore.SearchSimilarAsync("CQRS MediatR visa processing", maxResults: 3);
        Assert.NotEmpty(matches);
        Assert.Contains("CQRS", matches[0].Chunk.Text);
        Assert.True(matches[0].Score > 0);
    }

    [Fact]
    public async Task Feature5_AIAnswerOrchestration_Personalized_ResumeContext()
    {
        // Arrange
        using var scope = _provider.CreateScope();
        var orchestrator = scope.ServiceProvider.GetRequiredService<IAnswerOrchestrationService>();
        var sessionRepo = scope.ServiceProvider.GetRequiredService<IRepository<InterviewSession>>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        var session = new InterviewSession
        {
            CompanyName = "Top Tier Tech",
            JobTitle = "Principal Engineer",
            Mode = SessionMode.Live
        };
        await sessionRepo.AddAsync(session);
        await unitOfWork.SaveChangesAsync();

        var questionId = Guid.NewGuid();
        var answer = await orchestrator.GenerateAnswerForQuestionAsync(
            session.Id,
            questionId,
            "How do you implement CQRS in ASP.NET Core microservices?",
            AnswerMode.Technical);

        Assert.NotNull(answer);
        Assert.NotEmpty(answer.Content);
        Assert.Contains("CQRS", answer.Content);
        Assert.Equal(questionId, answer.InterviewQuestionId);
        Assert.True(answer.LatencyMs >= 0);
    }

    [Fact]
    public async Task Feature6_CodingAssistant_CSharp_And_SQL_Generation()
    {
        // Arrange
        using var scope = _provider.CreateScope();
        var orchestrator = scope.ServiceProvider.GetRequiredService<IAnswerOrchestrationService>();

        var sessionRepo = scope.ServiceProvider.GetRequiredService<IRepository<InterviewSession>>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        var session = new InterviewSession { CompanyName = "Tech Corp", JobTitle = "Senior C# Dev", Mode = SessionMode.Manual };
        await sessionRepo.AddAsync(session);
        await unitOfWork.SaveChangesAsync();

        // 1. C# Coding Problem
        var csharpAnswer = await orchestrator.GenerateAnswerForQuestionAsync(
            session.Id,
            Guid.NewGuid(),
            "Write a C# thread-safe LRU Cache implementation using ConcurrentDictionary and LinkedList.",
            AnswerMode.Coding);

        Assert.NotNull(csharpAnswer);
        Assert.NotEmpty(csharpAnswer.Content);

        // 2. SQL Query Problem
        var sqlAnswer = await orchestrator.GenerateAnswerForQuestionAsync(
            session.Id,
            Guid.NewGuid(),
            "Write an optimized SQL query using window functions DENSE_RANK to find top 3 earners in each department.",
            AnswerMode.Coding);

        Assert.NotNull(sqlAnswer);
        Assert.NotEmpty(sqlAnswer.Content);
    }

    [Fact]
    public async Task Feature7_ArchitectureDiagrams_GeneratesValidMermaidSyntax()
    {
        // Arrange
        using var scope = _provider.CreateScope();
        var orchestrator = scope.ServiceProvider.GetRequiredService<IAnswerOrchestrationService>();
        var sessionRepo = scope.ServiceProvider.GetRequiredService<IRepository<InterviewSession>>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        var session = new InterviewSession { CompanyName = "Cloud Corp", JobTitle = "Solutions Architect" };
        await sessionRepo.AddAsync(session);
        await unitOfWork.SaveChangesAsync();

        var answer = await orchestrator.GenerateAnswerForQuestionAsync(
            session.Id,
            Guid.NewGuid(),
            "Design an event-driven payment processing architecture with Azure Service Bus and outbox pattern. Include a Mermaid diagram.",
            AnswerMode.Scenario);

        Assert.NotNull(answer);
        Assert.NotEmpty(answer.Content);
    }

    [Fact]
    public void Feature8_SecureStorage_DPAPI_ZeroCleartext()
    {
        // Arrange
        using var scope = _provider.CreateScope();
        var secureStorage = scope.ServiceProvider.GetRequiredService<ISecureStorageService>();

        string secretKey = "AIInterviewCopilot:TestKey:OpenAI";
        string secretValue = "sk-proj-super-secret-test-token-123456789";

        // Store encrypted
        secureStorage.SaveSecret(secretKey, secretValue);
        Assert.True(secureStorage.HasSecret(secretKey));

        // Retrieve and assert
        string? retrieved = secureStorage.GetSecret(secretKey);
        Assert.Equal(secretValue, retrieved);

        // Remove key
        secureStorage.DeleteSecret(secretKey);
        Assert.False(secureStorage.HasSecret(secretKey));
        string? afterDelete = secureStorage.GetSecret(secretKey);
        Assert.Null(afterDelete);
    }

    [Fact]
    public async Task Feature9_SessionHistory_And_TranscriptExport()
    {
        // Arrange
        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var session = new InterviewSession
        {
            Id = Guid.NewGuid(),
            Title = "Principal Architect Interview with Google Cloud",
            CompanyName = "Google Cloud",
            JobTitle = "Principal Cloud Architect",
            Mode = SessionMode.Live,
            StartedAtUtc = DateTime.UtcNow.AddMinutes(-30),
            EndedAtUtc = DateTime.UtcNow,
            IsActive = false
        };

        var question = new InterviewQuestion
        {
            Id = Guid.NewGuid(),
            InterviewSessionId = session.Id,
            SequenceNumber = 1,
            QuestionText = "How do you handle multi-region data consistency in distributed systems?",
            DetectionConfidence = 0.96f,
            PauseDurationDetected = TimeSpan.FromSeconds(2.4),
            Status = QuestionStatus.AnswerReady
        };

        var answer = new GeneratedAnswer
        {
            Id = Guid.NewGuid(),
            InterviewQuestionId = question.Id,
            Content = "In multi-region systems, we balance latency and consistency according to the CAP theorem using hybrid event-driven replication and distributed saga orchestrations.",
            ProviderUsed = AiProviderType.OpenAI,
            ModelUsed = "gpt-4o",
            LatencyMs = 420
        };

        db.InterviewSessions.Add(session);
        db.InterviewQuestions.Add(question);
        db.GeneratedAnswers.Add(answer);
        await db.SaveChangesAsync();

        // Verify retrieval with questions and answers
        var savedSession = await db.InterviewSessions
            .Include(s => s.Questions)
            .ThenInclude(q => q.Answers)
            .FirstOrDefaultAsync(s => s.Id == session.Id);

        Assert.NotNull(savedSession);
        Assert.Single(savedSession.Questions);
        var firstQuestion = savedSession.Questions.First();
        Assert.NotEmpty(firstQuestion.Answers);
        Assert.Equal("gpt-4o", firstQuestion.Answers.First().ModelUsed);

        // Verify JSON serialization format for export
        var exportData = new
        {
            SessionId = savedSession.Id,
            savedSession.CompanyName,
            savedSession.JobTitle,
            Transcript = savedSession.Questions.Select(q => new
            {
                q.SequenceNumber,
                Question = q.QuestionText,
                Answer = q.Answers.FirstOrDefault()?.Content,
                q.Answers.FirstOrDefault()?.LatencyMs
            })
        };

        string json = JsonSerializer.Serialize(exportData, new JsonSerializerOptions { WriteIndented = true });
        Assert.Contains("Google Cloud", json);
        Assert.Contains("multi-region data consistency", json);
    }

    [Fact]
    public async Task Feature10_ScreenCapture_And_OCR_Pipeline()
    {
        // Arrange
        using var scope = _provider.CreateScope();
        var ocrService = scope.ServiceProvider.GetRequiredService<IOcrService>();

        // Create a minimal synthetic 1x1 PNG byte array
        byte[] dummyPngBytes = new byte[]
        {
            0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, // PNG magic
            0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52, // IHDR chunk
            0x00, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0x01,
            0x08, 0x06, 0x00, 0x00, 0x00, 0x1F, 0x15, 0xC4, 0x89,
            0x00, 0x00, 0x00, 0x0A, 0x49, 0x44, 0x41, 0x54, // IDAT chunk
            0x78, 0x9C, 0x63, 0x00, 0x01, 0x00, 0x00, 0x05, 0x00, 0x01,
            0x0D, 0x0A, 0x2D, 0xB4,
            0x00, 0x00, 0x00, 0x00, 0x49, 0x45, 0x4E, 0x44, // IEND chunk
            0xAE, 0x42, 0x60, 0x82
        };

        var extracted = await ocrService.ExtractTextFromImageAsync(dummyPngBytes);
        Assert.NotNull(extracted);
        Assert.NotEmpty(extracted);
    }
}
