using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Interop;

namespace MoyuFlow.Desktop;

internal static class WindowPlacement
{
    private static readonly string Folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MoyuFlow");
    private static readonly string FileName = Path.Combine(Folder, "window.json");
    private const int Normal = 1, Maximized = 3, RestoreToMaximized = 2;

    private record Settings(int Left, int Top, int Right, int Bottom, bool IsMaximized);

    // WINDOWPLACEMENT 的普通窗口矩形使用工作区坐标，不能直接赋给 WPF 的 DIP 属性。
    // 由 Windows 成对读写位置，让系统在外接屏断开后修正移出屏幕的窗口。
    [StructLayout(LayoutKind.Sequential)]
    private struct Placement
    {
        public int Length, Flags, Show;
        public int MinX, MinY, MaxX, MaxY;
        public int Left, Top, Right, Bottom;
    }

    [DllImport("user32.dll")]
    private static extern bool GetWindowPlacement(IntPtr hwnd, ref Placement placement);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPlacement(IntPtr hwnd, ref Placement placement);

    public static void Restore(Window window)
    {
        try
        {
            if (!File.Exists(FileName)) return;
            var saved = JsonSerializer.Deserialize<Settings>(File.ReadAllText(FileName));
            if (saved is null || (long)saved.Right - saved.Left is < 1 or > 65535 ||
                (long)saved.Bottom - saved.Top is < 1 or > 65535) return;

            var placement = new Placement
            {
                Length = Marshal.SizeOf<Placement>(),
                Show = saved.IsMaximized ? Maximized : Normal,
                Left = saved.Left, Top = saved.Top, Right = saved.Right, Bottom = saved.Bottom,
                MinX = -1, MinY = -1, MaxX = -1, MaxY = -1
            };
            SetWindowPlacement(new WindowInteropHelper(window).Handle, ref placement);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            // 本地偏好损坏或不可读时保留默认窗口，不阻塞离线服务启动。
        }
    }

    public static void Save(Window window)
    {
        var placement = new Placement { Length = Marshal.SizeOf<Placement>() };
        if (!GetWindowPlacement(new WindowInteropHelper(window).Handle, ref placement)) return;
        var saved = new Settings(placement.Left, placement.Top, placement.Right, placement.Bottom,
            placement.Show == Maximized || (placement.Flags & RestoreToMaximized) != 0);
        try
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(FileName, JsonSerializer.Serialize(saved));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // 偏好保存失败也必须继续关闭子进程。
        }
    }
}
