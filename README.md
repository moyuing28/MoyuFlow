# MoyuFlow

内部使用的固定路线 AGV 调度系统。先验证一台阿克曼车沿直线和四分之一圆弧行驶，再逐步扩展到四台。十台是未来评估目标。

[当前快捷键与地图操作](docs/MapInteraction.md) · [地图与工程设计](docs/MapDesign.md) · [开发路线](docs/Roadmap.md)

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

当前只提供本机 HTTP 服务。站点模型可离线测试，尚未开放地图 HTTP 接口，也未接入仿真或 MQTT。离线启动不会连接车辆。

## 单进程预览发布版监控页（P-02）

先按上文安装前端依赖，停止占用 5180 的开发服务。在仓库根目录执行以下命令。

```powershell
dotnet publish src/MoyuFlow.Server -c Release -o artifacts/P02/Server
.\artifacts\P02\Server\MoyuFlow.Server.exe
```

发布时自动构建 Vue 并复制到 Server 的 wwwroot。运行时只需 ASP.NET Core 10 运行时和完整发布目录，无需 Node.js 或 web.cmd。打开[监控页](http://127.0.0.1:5180/)，检查[状态页](http://127.0.0.1:5180/status)及[健康接口](http://127.0.0.1:5180/api/health)。按 Ctrl+C 退出。修改前端后需重新发布。自包含绿色包见 P-06。

## Windows 桌面启动（P-05）

需要 .NET 10 桌面和 ASP.NET Core 运行时、WebView2 Runtime。先安装前端依赖，在仓库根目录发布两个工程。更新前端或后端后重新发布 Server。

```powershell
dotnet publish src/MoyuFlow.Desktop -c Release -o artifacts/P05
dotnet publish src/MoyuFlow.Server -c Release -o artifacts/P05/Server
.\artifacts\P05\MoyuFlow.Desktop.exe
```

日常直接双击 artifacts/P05/MoyuFlow.Desktop.exe。桌面端从自身目录下的 Server 子目录启动隐藏服务，普通 Debug 构建不会自动准备这个目录。无需运行 run.cmd 或 web.cmd。若 5180 被占用，请先自行停止冲突服务，再点击“重新加载”。手动启动的服务不会被接管或终止。

标题栏仅显示软件名和四段版本号，例如 MoyuFlow v0.1.0.2。版本号与启动页一致，基础版本由 src/Directory.Build.props 定义。移动或缩放窗口后关闭并重新打开，确认位置、尺寸和最大化状态恢复。需要重置时，退出程序后删除 %LOCALAPPDATA%\MoyuFlow\window.json 即可，不影响地图面板布局。

验证窗口显示“后端已连接”和“离线模式”。再次双击应回到已有窗口。点击右上角 × 后，输入弹窗提示的 409666，按回车或点击“确认”退出并停止本次 Server。点击“取消”、按 Esc 或关闭弹窗可继续使用。此公开口令仅用于防误关。若子进程意外退出，可点击“重新加载”恢复。完整免安装包见 P-06。

## 统一发布菜单（P-14）

双击 publish.cmd，查看基础版本与已分配构建号。输入数字后按回车。

| 选择 | 发行包 | PowerShell 命令 |
|---|---|---|
| 1 | 绿色离线版 | `.\publish.ps1 -Edition Portable` |
| 2 | 标准安装版 | `.\publish.ps1 -Edition Setup` |
| 3 | 同时生成两种发行包 | `.\publish.ps1 -Edition Both` |
| 0 | 退出，不分配编号 | |

选 3 时需同时满足两种构建环境要求。两个包共用一次构建编号、构建时间和前端资源。全部成功后在 artifacts/releases/时间戳/ 生成 ZIP、安装 EXE 和汇总 version.txt，各包内部保留各自的版本记录。用 `.\tests\Test-ReleasePair.ps1 -Directory 发布目录路径` 核对双包版本。直接执行 publish.ps1 默认仍为绿色版。

## Windows x64 离线打包（P-06）

构建机准备上述开发环境，首次发布需联网。双击 publish.cmd 选择 1，或在仓库根目录用 PowerShell 运行 .\publish.ps1。缺少 Vite 时脚本会执行 npm ci，前端锁文件变化后应先重新执行 npm ci。脚本检查固定内核缓存，分别发布两个自包含程序，Server 发布时自动构建 Vue。首次下载约 437 MB，后续复用 artifacts/cache。每次发布创建新目录，预留约 3 GB 空间。

只分发 artifacts/releases/时间戳/MoyuFlow-v四段版本号-Portable.zip。将 ZIP 从 U 盘复制到目标 Windows x64 电脑，完整解压到本地可写目录，双击 MoyuFlow/MoyuFlow.Desktop.exe。保留 offline.txt、Server 和 WebView2Runtime。无需安装开发工具或启动其他服务。验收时断网检查离线状态、地图缩放、退出后进程清理。Windows 10 的固定版运行时有额外目录权限要求，见[微软分发说明](https://learn.microsoft.com/en-us/microsoft-edge/webview2/concepts/distribution)。维护者已确认跨电脑验证成功。

## 四段式软件版本（P-08）

在 `src/Directory.Build.props` 的 `MoyuFlowVersion` 中手动维护前三段（当前 0.1.0）。第四段为构建号，普通 dotnet build 和直接 dotnet publish 使用 0，不占用发布编号。通过 publish.cmd 发布时，脚本从 `build/last-build.txt` 读取上次编号，加一后传给 Desktop 和 Server，并核对两个 EXE 的文件版本。首次正式发布为 0.1.0.1。各段范围为 0～65534。预留后失败允许跳号，请勿回退计数。

单机发布后将 `build/last-build.txt` 纳入提交，换机前同步最新计数。多机发布时，先用历史最大构建号初始化共享文本文件，再将每台机器的 `MOYUFLOW_BUILD_COUNTER` 环境变量指向该文件的绝对路径。共享目录需支持独占锁和原子替换。不同步的独立副本可能重号。运行 `powershell.exe -NoProfile -File tests/Test-ReleaseVersion.ps1` 可用隔离计数文件验证编号规则。

## 发布标识和目录（P-09）

例如发布 0.1.0.2 时，时间戳目录内包含 MoyuFlow-v0.1.0.2-Portable.zip 和 version.txt。ZIP 内的 MoyuFlow 文件夹也带有同一份 version.txt，记录版本、构建时间（含时区）、Git 提交、平台、发行类型和 WebView2 版本。modified 表示发布前有未提交改动。启动页、标题栏和两个 EXE 的文件版本使用相同的四段编号。

发布和版本测试各自使用 artifacts/temp 下的独立目录，正常完成或脚本抛错时清理本次目录。强制中断可能留下残余。artifacts/cache 和历史发布包保留。可运行 `powershell.exe -NoProfile -File tests/Test-TemporaryBuild.ps1` 验证清理逻辑。独立 MQTT 实验仍在 experiments 下。

## 中文安装版（P-10）

构建机另需 Inno Setup 6（已验证 6.7.3），可运行 `winget install --id JRSoftware.InnoSetup --exact`。在仓库根目录执行以下命令。首次下载简体中文语言文件需要联网，校验后缓存到 artifacts/cache。

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\publish.ps1 -Edition Setup
```

输出示例为 artifacts/releases/时间戳/MoyuFlow-v0.1.0.4-Setup.exe 和 version.txt。双击 publish.cmd 选择 2 也可单独生成安装版。安装版使用系统运行时。P-11 在复制应用文件前检查 x64 .NET 10 桌面运行时、ASP.NET Core 10 和 WebView2，已满足时跳过下载。缺少时请以管理员身份运行安装程序并保持联网，向导会下载、校验、静默安装并复查。若提示重启，请重启后重新运行安装程序。网络受限时可改用绿色离线版。卸载 MoyuFlow 不会删除共享运行时。

先关闭运行中的软件。双击安装程序默认请求管理员权限，安装到 Program Files 下的 MoyuFlow，可选择其他盘的独立空目录。可选创建桌面快捷方式及安装后启动。开始菜单、快捷方式和已安装应用名称均为 MoyuFlow。暂不注册工程文件关联。

## 覆盖升级与修复（P-12）

正常退出已安装的 MoyuFlow 后，双击新版安装程序，核对新旧版本及原安装目录，确认后继续。新版沿用原目录，同版本重装可修复缺失的程序文件。升级保留用户配置和工程文件。请将客户工程保存在安装目录之外。若首次安装使用 /CURRENTUSER，后续安装需沿用相同范围。

从 0.1.0.6 起，安装器发现系统登记的版本更高时会阻止降级。此前发出的旧安装包没有该检查，请勿用它们覆盖新版。绿色版独立使用，不能作为安装版的升级目录。

## 卸载与用户设置（P-13）

先正常退出软件，从 Windows 已安装的应用或开始菜单的“卸载 MoyuFlow”启动卸载。安装目录中的桌面端或后端文件被占用时，退出相关程序后重试。卸载会移除程序和快捷方式，保留工程文件和共享运行时。

程序卸载后，如存在用户数据，默认选择“否”保留设置。选择“是”会清理弹窗路径下的窗口设置、面板布局及指定浏览器缓存，同一账户的绿色版也会受影响。静默卸载或检测到同一会话有绿色版运行时保留设置。使用其他管理员身份卸载时，请先核对弹窗中的用户目录。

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

首版计划由 Windows 桌面端提供完整编辑，普通浏览器优先支持查看与监控。独立的 `.mfp` 工程采用 UTF-8 JSON，保存在安装目录之外。保存与应用运行地图分开，软件升级和卸载均保留工程。工程读写及 Windows 双击打开尚未实现。

## 开发进度

**接续位置**　P-15 跨电脑安装验收已完成。03-3 已实现对象选择与只读属性联动，待桌面交互补验。04-1 坐标换算和 04-2 站点模型已通过离线验证。下一步为 **04-3 自定义站点类型、多选分类与多行备注**。

**当前可用**　C# 本机服务与 Vue 监控页共用离线模式。点击画布后按 `Tab` 切换专注模式。中键拖动平移，滚轮缩放，`Shift` + 滚轮旋转。左键点选对象，`Shift` + 左拖框选，单击空白清空选择。详见[地图快捷键与操作](docs/MapInteraction.md)。

**04-1 坐标换算**　内部用米和弧度。默认工程向右为 0°，现有 AGV 预设向上为 0°，均逆时针增加。预览固定使用默认约定。选中直线可看端点 1 指向端点 2 的角度。地图设置界面留到 04-8。

**04-2 站点模型**　C# [MapModel](src/MoyuFlow.Server/Map/MapModel.cs) 在内存中管理站点。改号保留内部 ID，拒绝重复站号和坐标重合。重合容差暂用 1 mm，可按地图指定。监控页仍显示静态示意图，04-6 再接入正式数据。工程读写、编辑界面和运动仿真尚未实现。见[地图设计与验收示例](docs/MapDesign.md)和[阶段计划](docs/Roadmap.md)。

**离线回归**　在仓库根目录执行以下命令。两项 C# 测试均为独立控制台程序，失败时返回非零退出码。前后端坐标换算测试共用 `tests/geometry-cases.json`，无需启动服务或连接车辆。

```powershell
dotnet build MoyuFlow.sln
dotnet run --project tests/MoyuFlow.Geometry.Tests --no-build
dotnet run --project tests/MoyuFlow.Map.Tests --no-build
Push-Location src/MoyuFlow.Web
node --test tests/*.test.mjs
npm.cmd run build
Pop-Location
```

截至 2026-12-17，正式工程已完成 C# 离线后端、Vue 监控页和健康检查代理。独立实验已由维护者验证 EMQX 转发诊断消息、程序收到一台实体车连续上报的 state。定位当时未初始化。未验证实车订单接受或运动，暂停现场联调，不自动连接生产 MQTT。

浏览器和 WPF + WebView2 桌面端共用 Vue 界面。监控页已支持折叠面板、拖动分隔线、记忆布局和恢复默认布局。静态 Canvas 示意图提供自适应网格、方向轴、比例尺、世界坐标读数及视图操作栏。AGV-01 为示意对象，只有后端健康检查读取真实服务。
