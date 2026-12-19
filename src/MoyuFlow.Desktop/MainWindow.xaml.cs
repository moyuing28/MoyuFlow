using System.IO;
using System.Reflection;
using System.ComponentModel;
using System.Windows;
using Microsoft.Web.WebView2.Core;

namespace MoyuFlow.Desktop;

public partial class MainWindow : Window
{
    private const string MonitorUrl = "http://127.0.0.1:5180/index.html";
    private bool closed;

    private readonly DemoServer server = new();

    public MainWindow()
    {
        InitializeComponent();
        var version = typeof(MainWindow).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!
            .InformationalVersion.Split('+')[0];
        VersionLabel.Text = $"离线演示  ·  v{version}";
        Title = $"MoyuFlow v{version}";
        SourceInitialized += (_, _) => WindowPlacement.Restore(this);
        server.Disconnected += () => ShowError("后端意外退出，请重新加载。");
    }

    private async void LoadMonitor(object sender, RoutedEventArgs e)
    {
        Retry.Visibility = Visibility.Collapsed;
        Loading.Visibility = Visibility.Visible;
        Message.Text = "正在启动本机离线服务…";
        try { await server.StartAsync(); }
        catch (Exception ex)
        {
            if (!closed)
            {
                server.Stop();
                ShowError(ex.Message);
            }
            return;
        }
        if (closed) return;
        Message.Text = "正在加载本机监控页…";
        try
        {
            var core = Browser.CoreWebView2;
            if (core is null)
            {
                // U 盘或安装目录可能只读，浏览器缓存和布局记忆按 Windows 用户隔离。
                var profile = Path.Combine(Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData), "MoyuFlow", "WebView2");
                // 离线包必须使用随包内核，避免在开发机上因系统已安装运行时而掩盖漏包。
                var runtime = Path.Combine(AppContext.BaseDirectory, "WebView2Runtime");
                var bundled = File.Exists(Path.Combine(AppContext.BaseDirectory, "offline.txt"));
                if (bundled && !File.Exists(Path.Combine(runtime, "msedgewebview2.exe")))
                    throw new FileNotFoundException("离线包缺少 WebView2Runtime，请完整解压后重试。");
                var env = await CoreWebView2Environment.CreateAsync(
                    browserExecutableFolder: bundled ? runtime : null, userDataFolder: profile);
                if (closed) return;
                await Browser.EnsureCoreWebView2Async(env);
                if (closed) return;

                core = Browser.CoreWebView2 ?? throw new InvalidOperationException("WebView2 初始化未完成。");
                core.Settings.AreDefaultContextMenusEnabled = false;
                core.Settings.AreBrowserAcceleratorKeysEnabled = false;
                core.Settings.IsZoomControlEnabled = false;
                core.Settings.IsPinchZoomEnabled = false;
                core.Settings.IsSwipeNavigationEnabled = false;
                core.NewWindowRequested += (_, args) => args.Handled = true;
                core.NavigationStarting += (_, args) => args.Cancel = args.Uri != MonitorUrl;
                core.NavigationCompleted += NavigationCompleted;
            }
            // 每次启动和重试都向本机服务确认入口页，避免复用上次发布的 HTML。
            var request = core.Environment.CreateWebResourceRequest(
                MonitorUrl, "GET", null, "Cache-Control: no-cache\r\n");
            core.NavigateWithWebResourceRequest(request);
        }
        catch (Exception ex)
        {
            if (closed) return;
            ShowError($"无法启动监控窗口，请检查 WebView2 运行时和用户目录权限。\n{ex.Message}");
        }
    }

    private void NavigationCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs e)
    {
        if (closed || !server.Running) return;
        if (!e.IsSuccess || e.HttpStatusCode is not (200 or 304))
        {
            ShowError("无法加载监控页，请检查 Server 目录中的 wwwroot 并重试。");
            return;
        }
        Notice.Visibility = Visibility.Collapsed;
        Browser.Visibility = Visibility.Visible;
        Browser.Focus();
    }

    private void ShowError(string text)
    {
        Loading.Visibility = Visibility.Collapsed;
        Browser.Visibility = Visibility.Hidden;
        Notice.Visibility = Visibility.Visible;
        Message.Text = text;
        Retry.Visibility = Visibility.Visible;
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        if (e.Cancel) return;
        var dialog = new ExitDialog { Owner = this };
        e.Cancel = dialog.ShowDialog() != true;
        if (!e.Cancel) WindowPlacement.Save(this);
    }

    protected override void OnClosed(EventArgs e)
    {
        closed = true;
        server.Dispose();
        Browser.Dispose();
        base.OnClosed(e);
    }
}
