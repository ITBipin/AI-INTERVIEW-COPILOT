# AI Interview Copilot — System Architecture

## 1. Architectural Overview

AI Interview Copilot is engineered strictly adhering to **Clean Architecture** principles and a modular monolith approach for a native Windows desktop experience powered by **.NET 10** and **WPF**.

```
+-------------------------------------------------------------+
|                      Presentation Layer                     |
|  AIInterviewCopilot.Desktop  |  AIInterviewCopilot.Overlay  |
+-------------------------------------------------------------+
                              |
                              v
+-------------------------------------------------------------+
|                      Application Layer                      |
|                  AIInterviewCopilot.Application             |
|     (Use Cases, Orchestration, Event Bus, Interfaces)       |
+-------------------------------------------------------------+
                 |                           ^
                 v                           |
+-----------------------------+ +-----------------------------+
|        Domain Layer         | |    Infrastructure Layer     |
| AIInterviewCopilot.Domain   | | AIInterviewCopilot.Infrastr |
|  (Entities, Enums, Events)  | | (EF SQLite, WASAPI, DPAPI,  |
|                             | |  OpenAI, OCR, Vector RAG)   |
+-----------------------------+ +-----------------------------+
                 ^                           ^
                 |                           |
+-------------------------------------------------------------+
|                        Worker Layer                         |
|                   AIInterviewCopilot.Worker                 |
|  (Audio Streams, VAD, Whisper STT, Smart Question Engine)   |
+-------------------------------------------------------------+
```

## 2. Core Architectural Tenets

1. **Strict Dependency Rule**:
   - `Domain` has zero external dependencies (pure POCOs, domain events, and repository interfaces).
   - `Application` depends only on `Domain`.
   - `Infrastructure` implements abstractions defined by `Application` and `Domain`.
   - `Desktop` and `Overlay` depend on `Application` abstractions.
2. **Local-First & Offline Resilience**:
   - SQLite handles all session, transcript, question, answer, and profile persistence locally.
   - Windows DPAPI securely encrypts API keys and cloud endpoints. No plaintext credentials in SQLite or configuration files.
3. **Reactive Internal Event Bus**:
   - High-performance `IInternalEventBus` coordinates asynchronous events (`AudioChunkReceived`, `TranscriptReceived`, `QuestionDetected`, `AnswerTokenStreamed`, `AnswerGenerated`) with zero thread blocking.
4. **Thread Isolation**:
   - High-throughput audio capture (WASAPI loopback at 16kHz) operates on isolated worker threads with bounded channels (`System.Threading.Channels`).
   - UI remains butter-smooth and responsive (0% thread starvation).

## 3. Project Structure

- `src/AIInterviewCopilot.Domain/`: Core business models, enums (`AudioSourceType`, `QuestionStatus`, `AnswerMode`, `AnswerTone`), events, and repository interfaces.
- `src/AIInterviewCopilot.Application/`: Application services, DTOs, interfaces (`IAudioCaptureService`, `ISpeechToTextProvider`, `IQuestionDetectionService`, `IAiProvider`, `IAnswerOrchestrationService`), and event bus.
- `src/AIInterviewCopilot.Infrastructure/`: SQLite EF Core DbContext, Repositories, Unit of Work, DPAPI secure storage, Serilog configuration, NAudio WASAPI loopback, and local RAG.
- `src/AIInterviewCopilot.Desktop/`: WPF MVVM application, modern dark/light themes, navigation shell, responsive dashboard, and module views.
- `src/AIInterviewCopilot.Overlay/`: Floating, draggable, always-on-top assistant window with opacity controls and hotkey bindings.
- `src/AIInterviewCopilot.Worker/`: In-process background processing pipeline for speech recognition, transcription, and pause detection.
- `tests/`: 4 dedicated xUnit test projects covering Domain, Application, Infrastructure, and Integration scenarios.

