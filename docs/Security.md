# AI Interview Copilot — Security & Privacy Architecture

## 1. Local-First Security Principles

1. **Zero Cloud Secret Persistence**:
   - API keys (`OpenAI_ApiKey`, `AzureOpenAI_ApiKey`, `AzureSpeech_ApiKey`) are **never** stored in plaintext inside `appsettings.json`, SQLite, or application logs.
   - Encrypted with the **Windows Data Protection API (DPAPI)** under `DataProtectionScope.CurrentUser` and persisted in `%LocalAppData%\AIInterviewCopilot\Vault\*.dat`. Only the current logged-in Windows user account can decrypt these tokens.
2. **Privacy-Preserving Audio Capture**:
   - Audio is buffered in bounded memory queues (`System.Threading.Channels.Channel<byte[]>`) with a 100-chunk cap.
   - Raw audio data is **never stored permanently** on disk.
   - Microphone capture is **disabled by default** until explicitly checked by the user in settings or the live dashboard.
3. **Explicit User-Initiated Screen Capture**:
   - No continuous background recording or stealth monitoring.
   - Screenshots are only captured upon explicit user trigger (hotkey `Ctrl + Shift + A` or dashboard button).
4. **Transparent identifiable Window**:
   - The floating overlay (`OverlayWindow`) is a standard Windows WPF window, identifiable in the Windows taskbar and Alt+Tab manager. It does not employ stealth injection or bypass mechanisms.
5. **Local Data Retention & Permanent Deletion**:
   - Users can purge all past interview records, transcripts, and cached questions at any time with one click from the General Settings view.

