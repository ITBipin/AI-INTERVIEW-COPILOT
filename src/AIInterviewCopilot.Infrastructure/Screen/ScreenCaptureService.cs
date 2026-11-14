using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using AIInterviewCopilot.Application.Interfaces;

namespace AIInterviewCopilot.Infrastructure.Screen;

public class ScreenCaptureService : IScreenCaptureService
{
    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    public byte[] CaptureFullScreen()
    {
        var bounds = System.Windows.Forms.Screen.PrimaryScreen?.Bounds 
            ?? new Rectangle(0, 0, 1920, 1080);
        return CaptureRegion(bounds.X, bounds.Y, bounds.Width, bounds.Height);
    }

    public byte[] CaptureActiveWindow()
    {
        var hWnd = GetForegroundWindow();
        if (hWnd != IntPtr.Zero && GetWindowRect(hWnd, out var rect))
        {
            int width = Math.Max(100, rect.Right - rect.Left);
            int height = Math.Max(100, rect.Bottom - rect.Top);
            return CaptureRegion(rect.Left, rect.Top, width, height);
        }
        return CaptureFullScreen();
    }

    public byte[] CaptureRegion(int x, int y, int width, int height)
    {
        if (width <= 0) width = 800;
        if (height <= 0) height = 600;

        using var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.CopyFromScreen(x, y, 0, 0, new Size(width, height), CopyPixelOperation.SourceCopy);
        }

        using var ms = new MemoryStream();
        bitmap.Save(ms, ImageFormat.Png);
        return ms.ToArray();
    }
}
