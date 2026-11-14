namespace AIInterviewCopilot.Domain.Enums;

public enum AudioSourceType
{
    SystemAudio = 0,
    Microphone = 1
}

public enum SessionMode
{
    Live = 0,
    Manual = 1
}

public enum QuestionStatus
{
    Captured = 0,
    Transcribing = 1,
    Accumulating = 2,
    CandidateQuestion = 3,
    CompleteQuestion = 4,
    ContextRetrieval = 5,
    AiGeneration = 6,
    AnswerReady = 7,
    Dismissed = 8
}

public enum QuestionDetectionMode
{
    Conservative = 0, // Higher silence threshold (3-5s), strict question syntax
    Balanced = 1,     // Moderate threshold (2-3s), standard question syntax
    Fast = 2          // Rapid response (1.5-2s), conversational triggers
}

public enum AiProviderType
{
    OpenAI = 0,
    AzureOpenAI = 1
}

public enum AnswerLength
{
    Short = 0,
    Medium = 1,
    Detailed = 2
}

public enum AnswerTone
{
    NaturalIndianEnglish = 0,
    ProfessionalEnglish = 1,
    TechnicalDetailed = 2,
    SimpleEnglish = 3
}

public enum AnswerMode
{
    Technical = 0,
    Scenario = 1,
    Behavioral = 2,
    Coding = 3
}

public enum DocumentFormatType
{
    Pdf = 0,
    Docx = 1,
    Txt = 2
}

