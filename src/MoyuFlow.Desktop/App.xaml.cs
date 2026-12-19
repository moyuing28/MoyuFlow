using System.Windows;

namespace MoyuFlow.Desktop;

public partial class App : Application
{
    private EventWaitHandle? activate;
    private RegisteredWaitHandle? listener;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        // 同一 Windows 会话内，后续启动只向首个窗口发激活通知。
        activate = new EventWaitHandle(false, EventResetMode.AutoReset,
            @"Local\MoyuFlow.Desktop.Activate", out var first);
        if (!first)
        {
            activate.Set();
            Shutdown();
            return;
        }

        var window = new MainWindow();
        window.Show();
        listener = ThreadPool.RegisterWaitForSingleObject(activate, (_, _) =>
            Dispatcher.InvokeAsync(() =>
            {
                if (window.WindowState == WindowState.Minimized)
                    window.WindowState = WindowState.Normal;
                window.Activate();
            }), null, Timeout.Infinite, false);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        listener?.Unregister(null);
        activate?.Dispose();
        base.OnExit(e);
    }
}
