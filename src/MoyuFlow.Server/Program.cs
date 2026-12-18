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
app.MapGet("/api/health", () => new { service = "MoyuFlow", mode = "offline" });
app.Run("http://127.0.0.1:5180");
