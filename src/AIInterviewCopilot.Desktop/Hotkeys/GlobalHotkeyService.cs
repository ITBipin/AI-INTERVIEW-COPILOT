using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using AIInterviewCopilot.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace AIInterviewCopilot.Desktop.Hotkeys;

public class GlobalHotkeyService : IDisposable
{
    private const int WM_HOTKEY = 0x0312;
    private const uint MOD_ALT = 0x0001;
    private const uint MOD_CONTROL = 0x0002;
    private const uint MOD_SHIFT = 0x0004;
    private const uint MOD_WIN = 0x0008;

    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private readonly Dictionary<int, Action> _hotkeyActions = new();
    private readonly ILogger<GlobalHotkeyService> _logger;
    private HwndSource? _source;
    private IntPtr _hwnd = IntPtr.Zero;
    private int _currentId = 9000;

    public GlobalHotkeyService(ILogger<GlobalHotkeyService> logger)
    {
        _logger = logger;
    }

    public void Initialize(Window window)
    {
        var helper = new WindowInteropHelper(window);
        _hwnd = helper.Handle;
        _source = HwndSource.FromHwnd(_hwnd);
        _source?.AddHook(HwndHook);
    }

    public bool Register(uint vk, bool ctrl, bool shift, bool alt, Action action)
    {
        if (_hwnd == IntPtr.Zero) return false;

        uint modifiers = 0;
        if (ctrl) modifiers |= MOD_CONTROL;
        if (shift) modifiers |= MOD_SHIFT;
        if (alt) modifiers |= MOD_ALT;

        int id = Interlocked.Increment(ref _currentId);
        bool success = RegisterHotKey(_hwnd, id, modifiers, vk);

        if (success)
        {
            _hotkeyActions[id] = action;
            _logger.LogInformation("Registered global hotkey Id={Id}, VK={Vk}, Modifiers={Mod}", id, vk, modifiers);
        }
        else
        {
            _logger.LogWarning("Failed to register global hotkey VK={Vk}, Modifiers={Mod}. It may be in use by another application.", vk, modifiers);
        }

        return success;
    }

    private IntPtr HwndHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_HOTKEY)
        {
            int id = wParam.ToInt32();
            if (_hotkeyActions.TryGetValue(id, out var action))
            {
                action();
                handled = true;
            }
        }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        if (_hwnd != IntPtr.Zero)
        {
            foreach (var id in _hotkeyActions.Keys)
            {
                UnregisterHotKey(_hwnd, id);
            }
            _hotkeyActions.Clear();
        }
        _source?.RemoveHook(HwndHook);
    }
}

