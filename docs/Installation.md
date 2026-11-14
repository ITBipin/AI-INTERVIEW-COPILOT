# AI Interview Copilot — Installation and Setup Guide

## 1. Prerequisites

- **Operating System**: Windows 10 (version 1903 or later) / Windows 11 (x64)
- **.NET Runtime**: .NET 10 SDK (`10.0.401` or later)
- **Audio Output**: A working audio output device (WASAPI loopback captures system sound from meeting platforms such as Microsoft Teams, Zoom, Google Meet).
- **Optional Microphone**: Standard USB or analog microphone.

## 2. Building from Source

Clone or open the workspace in the command line:

```powershell
# Restore dependencies and build the entire solution
dotnet build AIInterviewCopilot.sln

# Run all unit and integration tests
dotnet test AIInterviewCopilot.sln
```

## 3. Running the Application

To launch the desktop dashboard:

```powershell
dotnet run --project src/AIInterviewCopilot.Desktop/AIInterviewCopilot.Desktop.csproj
```

## 4. Initial Configuration

1. **AI Provider**:
   - Go to **AI Provider Settings** from the sidebar.
   - Enter your **OpenAI API Key** or **Azure OpenAI Endpoint + Deployment + API Key**.
   - Click **Save Credentials & Settings** (saved to Windows DPAPI).
2. **Audio Preferences**:
   - Navigate to **Audio & WASAPI Settings**.
   - Verify that your active playback device is selected.
   - Microphone capture is disabled by default for privacy; check the box if you want candidate speech captured as well.
3. **Resume & Target Role**:
   - Verify or update your profile in **Resume Manager** and **Project Knowledge** (pre-loaded with the JETT Visa Platform profile).

