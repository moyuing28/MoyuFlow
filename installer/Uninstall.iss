#include "UserSettings.iss"

function OpenEvent(Access: Cardinal; Inherit: Boolean; Name: String): THandle;
  external 'OpenEventW@kernel32.dll stdcall uninstallonly';
function CloseEventHandle(Handle: THandle): Boolean;
  external 'CloseHandle@kernel32.dll stdcall uninstallonly';

function InitializeUninstall: Boolean;
begin
  Result := not (FileBusy(ExpandConstant('{app}\MoyuFlow.Desktop.exe')) or
                 FileBusy(ExpandConstant('{app}\Server\MoyuFlow.Server.exe')));
  if not Result then
    SuppressibleMsgBox('请先正常退出 MoyuFlow 和后端服务，然后重新卸载。', mbError, MB_OK, IDOK);
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Root: String;
  Running: THandle;
begin
  // 程序已卸载后再询问，取消卸载或静默卸载均不清理个人设置。
  if (CurUninstallStep <> usPostUninstall) or UninstallSilent then Exit;
  Root := ExpandConstant('{localappdata}\MoyuFlow');
  if not DirExists(Root) then Exit;
  // 同一会话的绿色版也可能占用浏览器数据，此时只卸载程序。
  Running := OpenEvent($100000, False, 'Local\MoyuFlow.Desktop.Activate');
  if Running <> 0 then begin
    CloseEventHandle(Running);
    MsgBox('检测到正在运行的 MoyuFlow，已保留用户设置和缓存。', mbInformation, MB_OK);
    Exit;
  end;
  if MsgBox('是否同时清理窗口设置、面板布局和浏览器缓存？' + #13#10 +
    Root + #13#10#13#10 + '同一账户的绿色版也会重置这些设置。工程文件和共享运行时将保留。' + #13#10 + '选择“否”保留设置，方便重新安装后继续使用。',
    mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES then
    if not ClearUserSettings(Root) then
      MsgBox('部分设置或缓存未清理，可能正在使用或包含受保护文件。', mbInformation, MB_OK);
end;
