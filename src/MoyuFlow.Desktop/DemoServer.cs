using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Net.Http.Json;
using System.Net.Sockets;

namespace MoyuFlow.Desktop;

internal sealed class DemoServer : IDisposable
{
    private static readonly HttpClient Client = new(new HttpClientHandler
    {
        AllowAutoRedirect = false, UseProxy = false
    });
    private readonly CancellationTokenSource closing = new();
    private Process? child;
    public event Action? Disconnected;
    public bool Running => child is { HasExited: false };

    public async Task StartAsync()
    {
        if (Running) return;
        Stop();
        var folder = Path.Combine(AppContext.BaseDirectory, "Server");
        var exe = Path.Combine(folder, "MoyuFlow.Server.exe");
        if (!File.Exists(exe) || !File.Exists(Path.Combine(folder, "wwwroot", "index.html")))
            throw new FileNotFoundException($"请将完整的后端发布到 {folder}。");

        const string conflict = "本机端口 5180 已被占用，请先关闭占用该端口的服务，再重新加载。";
        using (var probe = new TcpListener(System.Net.IPAddress.Loopback, 5180))
        {
            try { probe.Start(); }
            catch (SocketException) { throw new InvalidOperationException(conflict); }
        }

        var start = new ProcessStartInfo(exe)
        {
            WorkingDirectory = folder, UseShellExecute = false,
            CreateNoWindow = true, RedirectStandardInput = true
        };
        start.Environment["MOYUFLOW_DESKTOP_CHILD"] = "1";
        var process = Process.Start(start) ?? throw new InvalidOperationException("无法创建后端进程。");
        child = process;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(closing.Token);
        timeout.CancelAfter(TimeSpan.FromSeconds(15));
        var token = timeout.Token;
        try
        {
            while (!process.HasExited)
            {
                try
                {
                    using var response = await Client.GetAsync("http://127.0.0.1:5180/api/health", token);
                    token.ThrowIfCancellationRequested();
                    // 端口预检与绑定之间可能有其他实例抢先启动，不能只看 HTTP 200。
                    if (!response.Headers.TryGetValues("X-MoyuFlow-Pid", out var ids) ||
                        !ids.SequenceEqual([process.Id.ToString()]))
                        throw new InvalidOperationException(conflict);
                    response.EnsureSuccessStatusCode();
                    var health = await response.Content.ReadFromJsonAsync<Health>(token);
                    if (health is not { Service: "MoyuFlow", Mode: "offline" })
                        throw new InvalidOperationException("后端未处于离线模式。");
                    token.ThrowIfCancellationRequested();
                    if (process.HasExited) break;
                    var dispatcher = App.Current.Dispatcher;
                    process.Exited += (_, _) => dispatcher.InvokeAsync(() =>
                    {
                        if (child == process) Disconnected?.Invoke();
                    });
                    process.EnableRaisingEvents = true;
                    return;
                }
                catch (HttpRequestException) { /* Kestrel 尚未开始监听 */ }
                await Task.Delay(200, token);
            }
            throw new InvalidOperationException($"后端启动失败，退出码 {process.ExitCode}。请检查发布目录和端口 5180。");
        }
        catch (OperationCanceledException) when (!closing.IsCancellationRequested)
        {
            throw new TimeoutException("等待后端健康检查超过 15 秒，请重新加载。");
        }
    }

    private record Health(string Service, string Mode);

    public void Stop()
    {
        var process = child;
        child = null;
        if (process is null) return;
        using (process)
        {
            try { process.StandardInput.Close(); }
            catch (IOException) { /* 后端已断开 */ }
            // 超时兜底只操作本次 Start 返回的句柄，绝不按名称或监听端口结束服务。
            if (!process.WaitForExit(3000))
                process.Kill();
        }
    }

    public void Dispose()
    {
        closing.Cancel();
        Stop();
        closing.Dispose();
    }
}
