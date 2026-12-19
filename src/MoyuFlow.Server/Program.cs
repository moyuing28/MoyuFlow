// 桌面端启动子进程时，工作目录可能与 Server 所在目录不同。
var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory
});
var app = builder.Build();

static IResult StatusPage() =>
    Results.Text("MoyuFlow | 后端已启动 · 离线模式 · 尚未连接车辆");

var index = Path.Combine(app.Environment.ContentRootPath, "wwwroot", "index.html");
if (File.Exists(index))
{
    app.UseStaticFiles();
    app.MapGet("/", () => Results.File(index, "text/html; charset=utf-8"));
}
else
{
    // 源码开发时由 Vite 提供监控页，保留原来的后端启动页。
    app.MapGet("/", StatusPage);
}

app.MapGet("/status", StatusPage);
// 初始化阶段只监听本机，不连接 MQTT，也不创建车辆任务。
var managed = Environment.GetEnvironmentVariable("MOYUFLOW_DESKTOP_CHILD") == "1";
if (managed)
{
    // 桌面端独占标准输入管道的写端。正常关闭或崩溃都会产生 EOF，
    // 无需按进程名寻找父进程，也不会影响手动启动的服务。
    if (!Console.IsInputRedirected) return;
    _ = Task.Run(() =>
    {
        try { Console.OpenStandardInput().ReadByte(); }
        catch (IOException) { /* 写端异常断开 */ }
        finally { app.Lifetime.StopApplication(); }
    });
}
app.MapGet("/api/health", (HttpResponse response) =>
{
    if (managed) response.Headers["X-MoyuFlow-Pid"] = Environment.ProcessId.ToString();
    return new { service = "MoyuFlow", mode = "offline" };
});
app.Run("http://127.0.0.1:5180");
