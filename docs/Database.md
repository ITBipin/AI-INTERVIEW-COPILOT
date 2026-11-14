# AI Interview Copilot — Database Specification

## 1. Overview

The persistent store is a local **SQLite** database managed with **Entity Framework Core 10**.
Database location: `%LocalAppData%\AIInterviewCopilot\ai_copilot.db`.

## 2. Entity Relational Model

```
+----------------+       1:N       +----------------------+
|  UserProfiles  |---------------->|       Resumes        |
+----------------+                 +----------------------+
        |
        | 1:N
        v
+----------------+       1:N       +----------------------+
|    Projects    |---------------->|   ProjectDocuments   |
+----------------+                 +----------------------+

+--------------------+   1:N       +----------------------+
| InterviewSessions  |------------>|  TranscriptSegments  |
+--------------------+             +----------------------+
        |
        | 1:N
        v
+--------------------+   1:N       +----------------------+
| InterviewQuestions |------------>|   GeneratedAnswers   |
+--------------------+             +----------------------+
        |
        | 1:N
        v
+--------------------+
|  ContextMemories   |
+--------------------+

+--------------------+             +----------------------+
|    AppSettings     |             |     HotkeyConfigs    |
+--------------------+             +----------------------+
```

## 3. Entity Details & Schema Definitions

| Entity | Primary Key | Key Attributes | Indexes |
|---|---|---|---|
| `UserProfiles` | `Guid Id` | `FullName`, `Title`, `YearsOfExperience`, `Summary`, `PrimarySkills`, `IsDefault` | `Id` |
| `Resumes` | `Guid Id` | `UserProfileId`, `Title`, `Format`, `RawContent`, `ExtractedSkills`, `ExtractedExperience` | `UserProfileId` |
| `JobDescriptions` | `Guid Id` | `CompanyName`, `RoleTitle`, `RawText`, `ExtractedRequiredSkills`, `ExtractedCloudTechnologies` | `Id` |
| `Projects` | `Guid Id` | `ProjectName`, `ClientName`, `Role`, `Technologies`, `BusinessContext`, `ScaleContext` | `UserProfileId` |
| `ProjectDocuments` | `Guid Id` | `ProjectId`, `Title`, `Format`, `Content`, `ChunkCount`, `IsEmbedded` | `ProjectId` |
| `InterviewSessions`| `Guid Id` | `Title`, `CompanyName`, `JobTitle`, `Mode`, `StartedAtUtc`, `EndedAtUtc`, `IsActive` | `Id`, `StartedAtUtc` |
| `TranscriptSegments`| `Guid Id` | `InterviewSessionId`, `SourceType`, `SpeakerLabel`, `Text`, `IsFinal`, `TimestampUtc` | `(InterviewSessionId, TimestampUtc)` |
| `InterviewQuestions`| `Guid Id` | `InterviewSessionId`, `SequenceNumber`, `QuestionText`, `Status`, `IsFollowUp` | `(InterviewSessionId, SequenceNumber)` |
| `GeneratedAnswers` | `Guid Id` | `InterviewQuestionId`, `Content`, `CodeSnippet`, `MermaidDiagram`, `LatencyMs` | `InterviewQuestionId` |
| `ContextMemories`  | `Guid Id` | `InterviewSessionId`, `SequenceNumber`, `Summary`, `KeyTopicsDiscussed` | `InterviewSessionId` |
| `AppSettings`      | `Guid Id` | `Key` (Unique), `Value`, `Category`, `Description`, `IsEncrypted` | `Key` (Unique) |
| `HotkeyConfigs`    | `Guid Id` | `ActionName` (Unique), `Description`, `Key`, `Ctrl`, `Shift`, `Alt`, `IsEnabled` | `ActionName` (Unique) |

## 4. Security & DPAPI Vault

API keys (`OpenAI_ApiKey`, `AzureOpenAI_ApiKey`) are **never** stored in plaintext within SQLite. They are encrypted using the Windows Data Protection API (`ProtectedData.Protect` under `DataProtectionScope.CurrentUser`) and saved in `%LocalAppData%\AIInterviewCopilot\Vault\*.dat`.

