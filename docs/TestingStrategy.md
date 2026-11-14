# AI Interview Copilot — Testing Strategy

## 1. Overview

Testing is structured across four layers following Clean Architecture boundaries:
- `AIInterviewCopilot.Domain.Tests`: Entity invariants, value objects, and domain events.
- `AIInterviewCopilot.Application.Tests`: Event bus pub/sub, smart question segmentation, and multi-sentence buffering.
- `AIInterviewCopilot.Infrastructure.Tests`: DPAPI cryptography, SQLite schema seeding, audio resampling, VAD signal analysis, document parsing, and local vector RAG search.
- `AIInterviewCopilot.Integration.Tests`: End-to-end dependency injection resolution, session lifecycle, and answer orchestration.

## 2. Tested Critical Scenarios

| Scenario | Test Method | Location |
|---|---|---|
| **Simple direct question** | `Scenario1_SimpleDirectQuestion_IsDetected` | `QuestionDetectionServiceTests.cs` |
| **Multi-sentence scenario** | `Scenario2_MultiSentenceQuestion_CriticalScenario_CombinedIntoSingleQuestion` | `QuestionDetectionServiceTests.cs` |
| **Follow-up question** | `Scenario3_FollowUpQuestion_IdentifiedAsFollowUp` | `QuestionDetectionServiceTests.cs` |
| **Interrupted question** | `Scenario4_IncompleteInterruptedQuestion_DoesNotPrematurelyTrigger` | `QuestionDetectionServiceTests.cs` |
| **Ordinary statement filter** | `Scenario5_OrdinaryConversationalStatement_DoesNotTriggerAnswer` | `QuestionDetectionServiceTests.cs` |
| **Duplicate suppression** | `Scenario6_DuplicateQuestion_IsSuppressed` | `QuestionDetectionServiceTests.cs` |
| **Voice Activity Detection** | `Vad_WhenSilence_ReturnsFalse`, `Vad_WhenAudibleSignalPresent_DetectsSpeech` | `AudioPipelineTests.cs` |
| **Audio Resampling** | `AudioResampler_StereoToMono16Khz_ConvertsProperly` | `AudioPipelineTests.cs` |
| **Resume Extraction** | `DocumentExtractor_ExtractsSkillsFromPlainTextResume` | `DocumentAndRagTests.cs` |
| **RAG Semantic Search** | `LocalVectorStore_RetrievesRelevantContext_WithoutCrossProjectMixing` | `DocumentAndRagTests.cs` |
| **DPAPI Encryption** | `DpapiSecureStorage_EncryptsAndDecryptsProperly` | `InfrastructureTests.cs` |
| **Database Seeding** | `DatabaseInitializer_SeedsDefaultProfileAndHotkeys` | `InfrastructureTests.cs` |
| **Offline AI Fallback** | `OpenAiProvider_WhenNoKeyConfigured_ProvidesIntelligentOfflineResponse` | `AiProviderTests.cs` |
| **End-to-End Workflow** | `FullInterviewWorkflow_LiveAndManualModes_ProduceAndPersistAnswers` | `EndToEndWorkflowTests.cs` |

## 3. Running Automated Tests

```powershell
dotnet test AIInterviewCopilot.sln --logger "console;verbosity=normal"
```

