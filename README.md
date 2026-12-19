# MoyuFlow

内部使用的固定路线 AGV 调度系统。先验证一台阿克曼车沿直线和四分之一圆弧行驶，再逐步扩展到四台。十台是未来评估目标。

## 新电脑安装开发环境（Windows）

以下步骤面向从源码运行的开发者。离线演示请直接使用下方 P-06 发布包。

1. 安装 Git（也可解压完整源码）、.NET 10 SDK 和带 npm 的 Node.js。本机已验证 SDK 10.0.405、Node.js 26.15.0、npm 11.21.3。可保留 .NET 6。
2. 重新打开 PowerShell，用 `dotnet --list-sdks`、`dotnet --list-runtimes`、`node -v` 和 `npm.cmd -v` 检查环境。
3. 确认源码中有 `src/MoyuFlow.Web/package-lock.json` 和 `web.cmd`。在含有 MoyuFlow.sln 的目录运行以下命令。首次下载依赖需要联网。

```powershell
dotnet build MoyuFlow.sln
Push-Location src/MoyuFlow.Web
npm.cmd ci
npm.cmd run build
Pop-Location
```

两次构建成功后依次运行 `run.cmd` 和 `web.cmd`。打开 [监控页](http://127.0.0.1:5173/)，应同时看到“后端已连接”和“离线模式”。日常启动无需重复安装。拉取新的锁文件后在前端目录重新运行 `npm.cmd ci`，它会清空并重建 node_modules。无需全局安装 Vue 或 Vite。

## 单独验证后端

后端目标框架为 net10.0。在仓库根目录运行 dotnet --version，应显示 10.0.x。global.json 选择已安装的最新稳定版 10.0 SDK（最低 10.0.100），也影响从仓库子目录调用的 CLI。其他目录未指定 SDK 的旧工程可能默认使用新 SDK。

1. 在工程根目录双击 build.cmd 编译。也可在 PowerShell 运行 dotnet build MoyuFlow.sln。
2. 双击 run.cmd，等控制台显示 Now listening。运行期间保留窗口。
3. 打开 [启动页](http://127.0.0.1:5180/)，应显示后端已启动。访问 [健康检查](http://127.0.0.1:5180/api/health) 应看到 service 为 MoyuFlow、mode 为 offline。
4. 回到控制台按 Ctrl+C 停止。端口占用时先检查是否已运行一个实例。

当前只提供本机 HTTP 服务。后端地图服务、仿真和 MQTT 尚未实现。离线启动不会连接车辆。

## 单进程预览发布版监控页（P-02）

先按上文安装前端依赖，停止占用 5180 的开发服务。在仓库根目录执行以下命令。

```powershell
dotnet publish src/MoyuFlow.Server -c Release -o artifacts/P02/Server
.\artifacts\P02\Server\MoyuFlow.Server.exe
```

发布时自动构建 Vue 并复制到 Server 的 wwwroot。运行时只需 ASP.NET Core 10 运行时和完整发布目录，无需 Node.js 或 web.cmd。打开[监控页](http://127.0.0.1:5180/)，检查[状态页](http://127.0.0.1:5180/status)及[健康接口](http://127.0.0.1:5180/api/health)。按 Ctrl+C 退出。修改前端后需重新发布。自包含绿色包仍待实现。

## Windows 桌面启动（P-05）

需要 .NET 10 桌面和 ASP.NET Core 运行时、WebView2 Runtime。先安装前端依赖，在仓库根目录发布两个工程。更新前端或后端后重新发布 Server。

```powershell
dotnet publish src/MoyuFlow.Desktop -c Release -o artifacts/P05
dotnet publish src/MoyuFlow.Server -c Release -o artifacts/P05/Server
.\artifacts\P04\MoyuFlow.Desktop.exe
```

日常直接双击 artifacts/P05/MoyuFlow.Desktop.exe。桌面端从自身目录下的 Server 子目录启动隐藏服务，普通 Debug 构建不会自动准备这个目录。无需运行 run.cmd 或 web.cmd。若 5180 被占用，请先自行停止冲突服务，再点击“重新加载”。手动启动的服务不会被接管或终止。

启动页和标题栏显示桌面版本，版本号由 MoyuFlow.Desktop.csproj 的 Version 定义。移动或缩放窗口后关闭并重新打开，确认位置、尺寸和最大化状态恢复。需要重置时，退出程序后删除 %LOCALAPPDATA%\MoyuFlow\window.json 即可，不影响地图面板布局。

验证窗口显示“后端已连接”和“离线模式”。再次双击应回到已有窗口。点击右上角 × 后，输入弹窗提示的 409666，按回车或点击“确认”退出并停止本次 Server。点击“取消”、按 Esc 或关闭弹窗可继续使用。此公开口令仅用于防误关。若子进程意外退出，可点击“重新加载”恢复。完整免安装包见 P-06。

## Windows x64 离线打包（P-06）

构建机准备上述开发环境，首次发布需联网。双击 publish.cmd，或在仓库根目录用 PowerShell 运行 .\publish.ps1。缺少 Vite 时脚本会执行 npm ci，前端锁文件变化后应先重新执行 npm ci。脚本检查固定内核缓存，分别发布两个自包含程序，Server 发布时自动构建 Vue。首次下载约 437 MB，后续复用 artifacts/cache。每次发布创建新目录，预留约 3 GB 空间。

只分发 artifacts/releases/时间戳/MoyuFlow-Demo-win-x64.zip。将 ZIP 从 U 盘复制到目标 Windows x64 电脑，完整解压到本地可写目录，双击 MoyuFlow/MoyuFlow.Desktop.exe。保留 offline.txt、Server 和 WebView2Runtime。无需安装开发工具或启动其他服务。验收时断网检查离线状态、地图缩放、退出后进程清理。Windows 10 的固定版运行时有额外目录权限要求，见[微软分发说明](https://learn.microsoft.com/en-us/microsoft-edge/webview2/concepts/distribution)。维护者已确认跨电脑验证成功。

## 版本化发布与安装版（计划中）

当前 publish.cmd 仍只生成 MoyuFlow-Demo-win-x64.zip。后续将支持单独或同时生成绿色离线版和在线安装版。同一次发布共用四段式版本号，输出到同一时间戳目录，例如：

- 绿色版 MoyuFlow-v0.1.0.12-Portable.zip
- 安装版 MoyuFlow-v0.1.0.12-Setup.exe
- 发布记录 version.txt

首次安装可选择其他盘，覆盖升级沿用原目录。桌面快捷方式、开始菜单和 Windows 应用名称统一为 MoyuFlow。详细规则见[开发路线](docs/Roadmap.md)。

## 从哪里读代码

- [Program.cs](src/MoyuFlow.Server/Program.cs) 是入口。每个 MapGet 把一个网址对应到一个处理函数，Run 启动监听。
- [前端目录](src/MoyuFlow.Web/README.md) 记录 Vue 界面的第一步。
- [架构](docs/Architecture.md) · [路线图](docs/Roadmap.md) · [版本记录](CHANGELOG.md) · [协作约定](AGENTS.md)

仓库关联 GitHub。现场地图、原始报文及本地配置放在根目录 local/，不要提交。推送前检查仓库可见性和暂存内容。

## Vue 监控页

安装带 npm 的 Node.js 后，先双击 run.cmd 启动后端，再双击 web.cmd 打开 [前端监控页](http://127.0.0.1:5173/)。保留两个窗口，结束时分别按 Ctrl+C。首次安装依赖需要联网。后端已连接且显示离线模式表示接口可用、未接入车辆。用“重新检测”刷新状态。

build.cmd 仅编译 .NET 工程。前端构建及代码入口见[前端说明](src/MoyuFlow.Web/README.md)。

## 独立实验

[单车 MQTT 本机验证](experiments/MqttTest/README.md) 使用临时回环 Broker 和合成数据，不接入正式服务或实车。
手动只读状态接收入口见[监听说明](experiments/MqttTest/README.md#手动只读监听)，与默认自检分开。
实验程序另支持 listen HOST all 和独立的 ping10 HOST，详见实验说明。

## 客户使用与工程文件（计划中）

客户通过软件界面编辑地图、操作任务和查看运行状态。后端业务逻辑由开发团队维护，编译后随软件交付，不提供客户侧二次开发或脚本编辑功能。

计划将站点、AGV 配置、直线和圆弧等保存为独立的地图工程文件（扩展名暂定 `.mfp`）。客户可在安装目录之外自行选择保存位置，软件升级和卸载均保留工程。工程读写及 Windows 双击打开功能尚未实现。

## 开发进度

**接续位置**　03-2 已完成。Windows 离线演示包 P-01 至 P-07 已完成，下一步从 P-08 开始统一版本管理并制作在线安装版。P-15 验收后恢复 03-3 对象选择与属性联动，详见[开发路线](docs/Roadmap.md)。

2026-12-18 已记录[地图操作与坐标约定](docs/MapInteraction.md)，包括鼠标手势、地图下方操作栏、属性编辑和道路连接规则，具体实现进度见该文档。

截至 2026-12-17，正式工程已完成 C# 离线后端、Vue 监控页和健康检查代理。独立实验已由维护者验证 EMQX 转发诊断消息、程序收到一台实体车连续上报的 state。定位当时未初始化。未验证实车订单接受或运动，暂停现场联调，不自动连接生产 MQTT。

已确定[技术路线](docs/Architecture.md)。C# 后端独立运行，浏览器和 WPF + WebView2 桌面端共用 Vue 界面，工程地图采用 Canvas 2D。v0.1 已完成浅色监控主页框架和静态 Canvas 示意图。点击面板标题或底部箭头独立折叠，拖动分隔线调整尺寸，点击地图后按 Tab 切换专注模式，在“视图”中恢复默认布局。AGV-01 为示意图，只有后端健康检查读取真实服务。03-1 已支持中键拖动平移、滚轮缩放、Shift + 滚轮旋转，均在地图上操作。右下角“复位”恢复初始视图。03-2 已加入自适应网格、方向轴、比例尺和底部操作栏。指针移入地图可查看世界坐标，悬停按钮查看操作说明。安装版验收后做对象选择和属性联动，基础地图编辑器安排在后续阶段，详见[路线图](docs/Roadmap.md)。
