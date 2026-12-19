[Setup]
AppId=MoyuFlow.Desktop
AppName=MoyuFlow
AppVersion={#ReleaseVersion}
AppVerName=MoyuFlow v{#ReleaseVersion}
VersionInfoVersion={#ReleaseVersion}
VersionInfoTextVersion={#ReleaseVersion}
VersionInfoProductVersion={#ReleaseVersion}
VersionInfoProductTextVersion={#ReleaseVersion}
VersionInfoProductName=MoyuFlow
UninstallDisplayName=MoyuFlow
UninstallDisplayIcon={app}\MoyuFlow.Desktop.exe
DefaultDirName={autopf}\MoyuFlow
DisableDirPage=no
DefaultGroupName=MoyuFlow
DisableProgramGroupPage=yes
PrivilegesRequired=admin
PrivilegesRequiredOverridesAllowed=commandline
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputBaseFilename=MoyuFlow-v{#ReleaseVersion}-Setup
SetupIconFile=..\src\MoyuFlow.Desktop\MoyuFlow.ico
WizardStyle=modern
DisableWelcomePage=no
Compression=lzma2
SolidCompression=yes
CloseApplications=no

[Languages]
Name: "zhCN"; MessagesFile: "{#ChineseFile}"

[Messages]
SetupWindowTitle=MoyuFlow v{#ReleaseVersion} 安装程序
WelcomeLabel2=将安装 MoyuFlow v{#ReleaseVersion}。%n%n请先关闭正在运行的 MoyuFlow。点击安装后将检查 .NET 10 桌面运行时、ASP.NET Core 10 运行时和 WebView2。缺少组件时将联网下载并安装，请保持网络畅通。

[Tasks]
Name: "desktopicon"; Description: "创建桌面快捷方式"; GroupDescription: "快捷方式"; Flags: unchecked

[Files]
Source: "{#Payload}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs

[Icons]
Name: "{group}\MoyuFlow"; Filename: "{app}\MoyuFlow.Desktop.exe"
Name: "{group}\卸载 MoyuFlow"; Filename: "{uninstallexe}"
Name: "{autodesktop}\MoyuFlow"; Filename: "{app}\MoyuFlow.Desktop.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\MoyuFlow.Desktop.exe"; Description: "启动 MoyuFlow"; Flags: nowait postinstall skipifsilent runasoriginaluser

[Code]
#include "Detect.iss"
#include "Prerequisites.iss"
#include "Upgrade.iss"
#include "Uninstall.iss"
