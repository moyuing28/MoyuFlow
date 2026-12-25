# 架构与边界

当前已实现 ASP.NET Core 本机服务、Vue 监控框架和 Canvas 2D 静态预览。示意车辆统一用矩形和一个坐标点表示，车体绕该点绘制旋转。本例前轮固定、后轮转向，参考点为前轴中心。示意图使用排版坐标，不用于导航。开发时浏览器访问 5173，Vite 将 /api 请求转给 5180 上的后端。以下是逐步落地的设计，初期用目录分模块。

P-02 发布时，Server 工程的 PublishVue 目标执行 npm run build，将 dist 复制到发布目录的 wwwroot。Program.cs 以程序目录定位资源。发布模式下浏览器访问 5180 的根路径加载 Vue，再同源请求 /api/health。缺少 index.html 时根路径显示启动状态，两种模式均保留 /status。

P-03 桌面入口为 src/MoyuFlow.Desktop/App.xaml。MainWindow 初始化 WebView2，将用户数据保存在 %LOCALAPPDATA%\MoyuFlow\WebView2，仅允许主窗口导航至本机 5180 的 /index.html。Vue 继续通过同源 API 获取离线状态。

P-04 由 App.xaml.cs 通过 Windows 会话内的命名事件通知已有窗口激活。MainWindow 调用 DemoServer，从程序目录下的 Server 启动隐藏子进程。启动前检查端口，随后最多等待 15 秒，核对健康响应的 X-MoyuFlow-Pid、服务名和离线模式。PID 只用于区分本机实例，不提供身份认证。

仅桌面子进程设置 MOYUFLOW_DESKTOP_CHILD=1。桌面端关闭标准输入写端时，Server 读到 EOF 后请求正常停止。正常退出最多等待 3 秒，超时只终止本次创建的进程。桌面端崩溃时由系统关闭管道。手动启动的 Server 不监视管道，未来正式调度服务继续独立运行。

P-05 由 MainWindow 在窗口句柄创建后调用 WindowPlacement.Restore，关闭前调用 Save。窗口的普通矩形使用 Windows 工作区坐标，通过 GetWindowPlacement 和 SetWindowPlacement 成对读写，保存在 %LOCALAPPDATA%\MoyuFlow\window.json。最小化状态不跨启动保留。WebView2 中的面板布局仍由 Vue 管理。

MainWindow.OnClosing 先打开 ExitDialog，只有口令正确并确认后才保存窗口位置并进入 OnClosed 清理后端。演示口令在弹窗中公开显示，仅防误操作，不提供权限控制。

P-06 的 publish.cmd 调用 publish.ps1，为 Desktop 和 Server 分别发布 win-x64 自包含运行时。脚本在新目录检查文件清单，将经 SHA256 校验的固定版 WebView2 解压到 WebView2Runtime。MainWindow 通过 offline.txt 识别离线包并显式指定内核目录。普通开发版继续使用系统运行时。固定版不自动升级，维护时从微软获取新版 CAB，验证微软签名后同步更新脚本的版本、下载地址和哈希。

P-09 发布入口为 publish.cmd → publish.ps1。build/TemporaryBuild.ps1 为每次执行创建独立临时目录，脚本在其中校验两端版本、生成发布记录并压缩，完成后将交付目录整体移入 releases。清理仅针对本次创建的临时目录。tests 下的构建回归测试使用同一机制，不消耗正式编号。

P-10 通过 publish.ps1 -Edition Setup 选择依赖系统运行时的发布模式，复用版本分配、前端构建、文件检查与临时目录清理。build/Installer.ps1 定位 ISCC.exe，并校验来自 [Inno Setup 官方翻译页](https://jrsoftware.org/inno-setup/translations) 的简体中文资源。installer/MoyuFlow.iss 使用固定 AppId MoyuFlow.Desktop，版本号只用于显示和文件标识。默认安装到所有用户的 Program Files，测试可传 /CURRENTUSER。安装目录保留 Server 子目录，省略 offline.txt 和固定内核，由桌面端选择系统 WebView2。

P-11 由 installer/MoyuFlow.iss 引入 Detect.iss 和 Prerequisites.iss。PrepareToInstall 在写入应用前检查 x64 稳定版 10.0.x 框架和 WebView2 注册信息。全机安装只接受全机 WebView2，当前用户安装也接受用户级 WebView2，缺少 .NET 时需改用管理员安装。下载地址和 SHA256 维护在 RuntimeSources.iss，更新时核对微软签名并同步替换。WebView2 采用在线引导程序，校验的是引导程序本身。下载失败或安装后复查未通过会中止应用安装，已装好的共享组件保留。

联网测试可在仓库根目录用 ISCC.exe /Oartifacts\temp tests\RuntimeCheck.iss 编译测试向导，运行生成的 RuntimeCheck.exe。测试模拟缺少三项依赖，复用实际下载及校验流程，仅记录安装参数，不执行下载的文件。实际系统检测和运行时安装仍需单独验收。

P-12 的 installer/Upgrade.iss 使用固定 AppId 对应的 Windows 卸载记录读取 DisplayVersion 和 InstallLocation。按安装范围区分当前用户和全机，禁止跨范围复用目录。按四段数值比较版本，交互模式下确认升级或修复，静默安装仍执行降级检查。写入前复查记录和两个程序的文件占用，不强关进程，不清空安装目录。

在未安装 MoyuFlow 的测试账户运行 tests/Test-Upgrade.ps1 -Previous 旧版安装包路径 -Current 新版安装包路径。脚本需要 Inno Setup、已缓存的中文资源和系统运行时，使用当前用户的真实安装记录和临时目录，结束时卸载测试副本。低版本测试包由当前安装脚本编译。

P-13 由 installer/Uninstall.iss 检查程序占用，程序卸载后再询问是否清理个人设置。installer/UserSettings.iss 仅处理当前卸载账户的 window.json 及 WebView2/EBWebView/Default 下指定存储和缓存目录，跳过链接、目录联接和 .mfp 文件。其他配置目录、用户工程和共享运行时不纳入清理。tests/UserSettingsCheck.iss 在临时目录验证清理边界，tests/Test-Upgrade.ps1 的目标安装包需为 P-13 或更高版本。

P-14 由 publish.cmd 进入 publish.ps1 的 Menu 模式，命令行也可指定 Portable、Setup 或 Both。双包发布在循环外分配版本，先构建安装版，再通过 ReusePublishedVue 跳过第二次前端编译，把安装版的 wwwroot 复制到绿色版。两种发布目录隔离，全部成功后才将交付目录移入 releases。

## 界面与后端分工

- 浏览器和 WPF + WebView2 桌面端共用 Vue 3 + TypeScript 页面。当前 Canvas 2D 负责静态预览和选择，操作入口见[快捷键与操作](MapInteraction.md)。
- 后续分地图编辑、仿真、运行监控和工程调试四种模式。桌面端优先实现完整编辑和本地工程读写，普通浏览器初期提供查看与监控。Vue 在本地预览拖动、吸附和绘图，确认后通过 API 提交一次编辑请求。
- 04-1 已在 [Server/Map/Geometry](../src/MoyuFlow.Server/Map/Geometry) 实现世界位置、车体局部偏移和航向换算，纯计算不依赖 HTTP。现有 AGV 的局部轴向单独放在 Vehicles。Vue 只做输入和读数换算，Camera 负责世界坐标与屏幕像素之间的转换。两端通过共用样例离线核对。
- 04-2 的 [MapModel](../src/MoyuFlow.Server/Map/MapModel.cs) 管理单份编辑地图的站点、编号和重合校验。站点按内部 ID 存储，站号索引指向 ID。调用者通过只读集合查看站点，修改时由模型统一校验并更新。当前通过离线测试调用，未注册地图 HTTP 接口。静态画布仍使用独立示意数据。
- C# 后端将统一管理地图、工程文件和车辆状态，负责几何校验、路径规划、碰撞检测、交通管制和设备通讯。算法使用米和弧度，独立于屏幕像素、工程显示预设和车辆协议。详见[坐标、道路与工程约定](MapDesign.md)。
- 仿真采用独立数据源。后端通过 SignalR 推送状态，各窗口独立维护视角、选中对象和面板布局。验收时打开两个窗口，分别缩放和折叠面板，确认同一辆模拟车的位置与航向同步，刷新其中一个窗口后能恢复当前状态。
- 地图查询 API 供业务模块读取站点、道路方向约束和运行版本。编辑与调度使用独立的地图数据。用户保存工程后，仍需通过校验并显式应用才能切换运行快照。
- 后端业务逻辑和脚本由开发团队内部维护，编译后随软件发布。业务层与调度核心、车辆协议保持分离。客户通过界面操作，不提供客户侧二次开发入口。

## 工程文件与安装目录（计划中）

客户在安装目录和本机缓存之外选择工程位置。安装、升级和卸载均不得覆盖或删除客户工程。独立的 `.mfp` 文件采用 UTF-8 JSON，保存站点、分类、道路连接、车辆配置和显示约定，不包含可执行业务脚本。格式版本独立于软件版本，旧工程在内存中逐级迁移，升级格式后首次保存前备份。无需兼容 ProfControl 的 `.rpj`。

计划支持从界面或 Windows 双击打开工程。若桌面端已运行，后续实例将文件路径交给已有窗口。后端负责读取和校验，打开工程不自动发布运行地图或下发车辆指令。

## 一次导航请求如何流转

1. Vue 将目标站点提交给后端。浏览器和 WPF + WebView2 桌面窗口加载同一份页面，按可用功能开放操作。
2. 独立业务层把搬运需求拆成导航、取放等步骤。导航模块根据有向道路、进出朝向及最小转弯半径判断路线是否可行。
3. 调度核心管理任务和道路占用，通过统一车辆接口调用仿真驱动或自定义 VDA 驱动。仿真使用独立状态，不创建实车连接。
4. 后端维护唯一车辆状态，计划通过 SignalR 推送给各页面。关闭页面仅断开显示连接。任务完成以驱动反馈为依据。

## 实车前必须核对

- 地图导出涉及像素、世界坐标和 RTK 坐标。用已知点验证比例、轴向、原点和航向，核对圆弧起终点、圆心与切向连续性。
- 参考旧工程 VDA5050/EventInit.cs 和 RecvData.cs。核实圆心轴交换及偏移、实际字段和动作反馈，不能直接假定符合标准协议。
- 先只读核对位置、离线和故障状态。控制切换前确认唯一指令源，验证断线、重连和重复消息处理。
- 开放局域网前补充身份验证、权限和传输保护。首版仅监听本机。
