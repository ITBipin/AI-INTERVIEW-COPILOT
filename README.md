# AI Interview Copilot — Windows Desktop Application

[![.NET 10](https://img.shields.io/badge/.NET-10.0-blue.svg)](https://dotnet.microsoft.com/)
[![Architecture](https://img.shields.io/badge/Architecture-Clean%20Architecture-green.svg)](#architecture)
[![UI](https://img.shields.io/badge/Desktop-WPF%20MVVM-purple.svg)](#desktop-ui)
[![Security](https://img.shields.io/badge/Security-Windows%20DPAPI-orange.svg)](#security)

A full-featured personal AI interview assistance application built specifically for Windows desktop using **.NET 10**, **WPF**, **Clean Architecture**, and **Entity Framework Core with SQLite**.

---

## Key Features

1. **Clean Architecture**: Domain, Application, Infrastructure, Desktop (WPF MVVM), Overlay, and Worker.
2. **Local-First & Offline Resilience**: SQLite database created locally with automatic schema seeding.
3. **Windows DPAPI Security**: API keys and endpoints encrypted with CurrentUser DPAPI.
4. **All 12 Modules Implemented**:
   - 📊 Executive Dashboard (Live metrics, active telemetry)
   - 🎙️ Live Interview Copilot (Real-time transcription & answer generation)
   - ✍️ Manual Interview Assistant (Mode, length, and tone selection)
   - 📄 Resume Manager (Skill & achievement extraction)
   - 📋 Job Description Intelligence (Cloud & architecture requirements)
   - 🧠 Project Knowledge / RAG Profile (Pre-seeded with Musafir.com JETT Visa Platform)
   - 💻 Coding Assistant (C#, SQL Server, DSA complexity analysis & xUnit test generation)
   - 🖥️ Screen Analyzer & Vision (Region OCR & architectural defect detection)
   - 📜 Interview Session History (Search, filter, TXT/JSON export)
   - 🤖 AI Provider Settings (OpenAI gpt-4o, Azure OpenAI)
   - 🔊 WASAPI Audio & Microphone Configuration
   - ⚙️ Preferences, Hotkeys & Privacy Controls

---

## Quick Start

### Build
```powershell
dotnet build AIInterviewCopilot.sln
```

### Test
```powershell
dotnet test AIInterviewCopilot.sln
```

### Run
```powershell
dotnet run --project src/AIInterviewCopilot.Desktop/AIInterviewCopilot.Desktop.csproj
```

---

## Documentation Links

- [System Architecture](file:///docs/Architecture.md)
- [Database Specification](file:///docs/Database.md)
- [Interfaces & API](file:///docs/API.md)
- [Installation Guide](file:///docs/Installation.md)
- [User Guide](file:///docs/UserGuide.md)
- [Development Roadmap](file:///docs/DevelopmentRoadmap.md)

