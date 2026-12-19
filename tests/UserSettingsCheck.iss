; 仅在安装器私有临时目录中构造测试数据，不访问真实用户配置。
[Setup]
AppName=MoyuFlow Settings Check
AppVersion=1
PrivilegesRequired=lowest
CreateAppDir=no
Uninstallable=no
OutputBaseFilename=UserSettingsCheck

[Code]
#include "..\installer\UserSettings.iss"

function GetCustomSetupExitCode: Integer;
var
  Root, Profile, Cache: String;
begin
  Result := 10;
  Root := ExpandConstant('{tmp}\MoyuFlow');
  Profile := Root + '\WebView2\EBWebView\Default';
  Cache := Profile + '\Cache\nested';
  if not ForceDirectories(Cache) then Exit;
  if not ForceDirectories(Profile + '\Local Storage') then Exit;
  if not SaveStringToFile(Root + '\window.json', '{}', False) then Exit;
  if not SaveStringToFile(Root + '\车间.mfp', 'keep', False) then Exit;
  if not SaveStringToFile(Profile + '\other.txt', 'keep', False) then Exit;
  if not SaveStringToFile(Cache + '\test.MFP', 'keep', False) then Exit;
  if not SaveStringToFile(Cache + '\temp.bin', 'remove', False) then Exit;
  if not SaveStringToFile(Profile + '\Local Storage\layout', 'remove', False) then Exit;
  Result := 11;
  if ClearUserSettings(Root) then Exit;
  if FileExists(Root + '\window.json') or FileExists(Cache + '\temp.bin') or
     DirExists(Profile + '\Local Storage') then Exit;
  Result := 12;
  if not FileExists(Root + '\车间.mfp') or not FileExists(Cache + '\test.MFP') or
     not FileExists(Profile + '\other.txt') then Exit;
  if not DeleteFile(Cache + '\test.MFP') then Exit;
  if not ClearUserSettings(Root) or DirExists(Profile + '\Cache') then Exit;
  Log('Settings cleanup and project protection passed');
  Result := 0;
end;
