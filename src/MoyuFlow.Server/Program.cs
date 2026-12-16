var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// 初始化阶段只监听本机，不连接 MQTT，也不创建车辆任务。
app.MapGet("/", () => Results.Text("MoyuFlow | 后端已启动 · 离线模式 · 尚未连接车辆"));
app.MapGet("/api/health", () => new { service = "MoyuFlow", mode = "offline" });
app.Run("http://127.0.0.1:5180");
