; 隔离验证真实下载和校验流程。模拟缺少全部组件，不执行下载的程序，不注册应用。
[Setup]
AppName=MoyuFlow Runtime Test
AppVersion=1
PrivilegesRequired=lowest
CreateAppDir=no
Uninstallable=no
OutputBaseFilename=RuntimeCheck
SetupLogging=yes

[Code]
var
  Count: Integer;

function RuntimeReady(Index: Integer): Boolean;
begin
  Result := Index < Count;
end;

function CanInstallDotNet: Boolean;
begin
  Result := True;
end;

function RunRuntimeInstaller(const FileName, Params: String; var Code: Integer): Boolean;
begin
  Log('Verified only: ' + ExtractFileName(FileName) + ' ' + Params);
  Count := Count + 1;
  Code := 0;
  Result := True;
end;

#include "..\installer\Prerequisites.iss"

function GetCustomSetupExitCode: Integer;
begin
  if Count = 3 then Result := 0 else Result := 10;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := PrepareRuntimes(NeedsRestart);
end;
