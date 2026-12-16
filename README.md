# MoyuFlow

内部使用的固定路线 AGV 调度系统。先验证一台阿克曼车沿直线和四分之一圆弧行驶，再逐步扩展到四台。十台是未来评估目标。

## 第一次运行

当前为工程初始化版。Windows 开发机使用 .NET SDK 6.0.417，目标框架 net6.0。仅限本地开发，部署前升级到受支持的 SDK 和运行时。

1. 在工程根目录双击 build.cmd 编译。也可在 PowerShell 运行 dotnet build MoyuFlow.sln。
2. 双击 run.cmd，等控制台显示 Now listening。运行期间保留窗口。
3. 打开 [启动页](http://127.0.0.1:5180/)，应显示后端已启动。访问 [健康检查](http://127.0.0.1:5180/api/health) 应看到 service 为 MoyuFlow、mode 为 offline。
4. 回到控制台按 Ctrl+C 停止。端口占用时先检查是否已运行一个实例。

当前只提供本机 HTTP 服务。地图、仿真、桌面窗口和 MQTT 尚未实现。离线启动不会连接车辆。

## 从哪里读代码

- [Program.cs](src/MoyuFlow.Server/Program.cs) 是入口。每个 MapGet 把一个网址对应到一个处理函数，Run 启动监听。
- [前端目录](src/MoyuFlow.Web/README.md) 记录 Vue 界面的第一步。
- [架构](docs/Architecture.md) · [路线图](docs/Roadmap.md) · [版本记录](CHANGELOG.md) · [协作约定](AGENTS.md)

仓库关联 GitHub。现场地图、原始报文及本地配置放在根目录 local/，不要提交。推送前检查仓库可见性和暂存内容。
