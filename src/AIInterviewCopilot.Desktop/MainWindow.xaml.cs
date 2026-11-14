using System.Windows;
using AIInterviewCopilot.Desktop.Hotkeys;
using AIInterviewCopilot.Desktop.ViewModels;
using AIInterviewCopilot.Overlay;

namespace AIInterviewCopilot.Desktop;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private readonly OverlayWindow _overlayWindow;
    private readonly GlobalHotkeyService _hotkeyService;

    public MainWindow(
        MainViewModel viewModel,
        OverlayWindow overlayWindow,
        GlobalHotkeyService hotkeyService)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _overlayWindow = overlayWindow;
        _hotkeyService = hotkeyService;

        DataContext = viewModel;

        Loaded += async (s, e) =>
        {
            await _viewModel.DashboardVm.LoadMetricsAsync();

            // Initialize global hotkey listener
            _hotkeyService.Initialize(this);

            // Register Hotkeys (0x53 = 'S', 0x20 = 'SPACE', 0x48 = 'H', 0x41 = 'A', 0x43 = 'C', 0x52 = 'R', 0x58 = 'X')
            // Ctrl + Shift + S: Toggle Session
            _hotkeyService.Register(0x53, ctrl: true, shift: true, alt: false, () =>
            {
                if (_viewModel.LiveInterviewVm.IsSessionActive)
                    _ = _viewModel.LiveInterviewVm.StopSessionAsync();
                else
                    _ = _viewModel.LiveInterviewVm.StartSessionAsync();
            });

            // Ctrl + Shift + Space: Generate Answer in Manual Mode
            _hotkeyService.Register(0x20, ctrl: true, shift: true, alt: false, () =>
            {
                _ = _viewModel.ManualInterviewVm.GenerateAnswerAsync();
            });

            // Ctrl + Shift + H: Toggle Overlay Window
            _hotkeyService.Register(0x48, ctrl: true, shift: true, alt: false, () =>
            {
                if (_overlayWindow.IsVisible)
                    _overlayWindow.Hide();
                else
                    _overlayWindow.Show();
            });

            // Ctrl + Shift + A: Trigger Screen Analysis
            _hotkeyService.Register(0x41, ctrl: true, shift: true, alt: false, () =>
            {
                _ = _viewModel.ScreenAnalyzerVm.CaptureScreenAsync();
            });
        };

        Closing += (s, e) =>
        {
            _hotkeyService.Dispose();
            _overlayWindow.Close();
        };
    }
}
