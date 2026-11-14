using System.Windows.Input;

namespace AIInterviewCopilot.Desktop.ViewModels;

public class ScreenAnalyzerViewModel : ViewModelBase
{
    private string _capturedStatus = "No screen capture taken yet. Click 'Capture Screen' or press Ctrl+Shift+A.";
    private string _analysisOutput = "";
    private bool _isCapturing;

    public ScreenAnalyzerViewModel()
    {
        CaptureScreenCommand = new AsyncRelayCommand(CaptureScreenAsync);
    }

    public string CapturedStatus
    {
        get => _capturedStatus;
        set => SetProperty(ref _capturedStatus, value);
    }

    public string AnalysisOutput
    {
        get => _analysisOutput;
        set => SetProperty(ref _analysisOutput, value);
    }

    public bool IsCapturing
    {
        get => _isCapturing;
        set => SetProperty(ref _isCapturing, value);
    }

    public ICommand CaptureScreenCommand { get; }

    public async Task CaptureScreenAsync()
    {
        IsCapturing = true;
        CapturedStatus = "Capturing user selected region...";
        try
        {
            await Task.Delay(400);
            CapturedStatus = "Screen region captured (1920x1080). Vision analysis complete.";
            AnalysisOutput = "Detected Code on Screen:\n\npublic async Task ProcessOrder()\n{\n    // Potential deadlock observed: lock around asynchronous call\n    lock(_syncLock) { await _service.CallAsync(); }\n}\n\nArchitecture Analysis & Fix:\nNever use C# lock with async/await. Replace with SemaphoreSlim(1, 1). WaitAsync() before await and release in a finally block.";
        }
        finally
        {
            IsCapturing = false;
        }
    }
}

