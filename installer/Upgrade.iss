const
  UninstallKey = 'Software\Microsoft\Windows\CurrentVersion\Uninstall\MoyuFlow.Desktop_is1';
  TargetVersion = '{#ReleaseVersion}';

var
  PreviousDir, PreviousVersion: String;

function ReadInstallation(var Folder, Version: String): String;
var
  Root, Other: Integer;
  OldNumber, NewNumber: Int64;
begin
  Result := '';
  Folder := '';
  Version := '';
  if IsAdminInstallMode then begin
    Root := HKLM64;
    Other := HKCU64;
  end else begin
    Root := HKCU64;
    Other := HKLM64;
  end;
  // 不将另一个安装范围的路径交给当前权限的安装器写入。
  if RegKeyExists(Other, UninstallKey) then begin
    Result := '检测到另一安装范围的 MoyuFlow。请使用原来的安装方式（所有用户或 /CURRENTUSER）。';
    Exit;
  end;
  if not RegKeyExists(Root, UninstallKey) then Exit;
  if not RegQueryStringValue(Root, UninstallKey, 'InstallLocation', Folder) or
     not RegQueryStringValue(Root, UninstallKey, 'DisplayVersion', Version) or
     (Length(Folder) <= 3) or not StrToVersion(Version, OldNumber) or
     not StrToVersion(TargetVersion, NewNumber) then begin
    Result := '无法确认原安装目录或版本，请检查 Windows 中的 MoyuFlow 安装记录。';
    Exit;
  end;
  Folder := RemoveBackslashUnlessRoot(Folder);
  // 按四段数值比较，确保 .10 大于 .9。
  if ComparePackedVersion(OldNumber, NewNumber) > 0 then
    Result := '已安装 MoyuFlow v' + Version + '，不能降级至 v' + TargetVersion + '。';
end;

function InitializeSetup: Boolean;
var
  Reason, Action: String;
begin
  Reason := ReadInstallation(PreviousDir, PreviousVersion);
  Result := Reason = '';
  if not Result then begin
    Log('Blocked: ' + Reason);
    SuppressibleMsgBox(Reason, mbError, MB_OK, IDOK);
    Exit;
  end;
  if PreviousDir = '' then Exit;
  if PreviousVersion = TargetVersion then Action := '修复' else Action := '升级';
  Log('MoyuFlow ' + PreviousVersion + ' -> ' + TargetVersion + ' at ' + PreviousDir);
  if not WizardSilent then
    Result := MsgBox('当前版本：v' + PreviousVersion + #13#10 +
      '安装版本：v' + TargetVersion + #13#10 + '安装目录：' + PreviousDir + #13#10#13#10 +
      '将保留用户设置和工程文件。是否继续' + Action + '？',
      mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES;
end;

<event('InitializeWizard')>
procedure RestoreInstallPath;
begin
  if PreviousDir <> '' then WizardForm.DirEdit.Text := PreviousDir;
end;

function ShouldSkipPage(PageID: Integer): Boolean;
begin
  Result := (PageID = wpSelectDir) and (PreviousDir <> '');
end;

function FileBusy(const Path: String): Boolean;
var
  Stream: TFileStream;
begin
  Result := False;
  if not FileExists(Path) then Exit;
  // 只探测目标目录中的文件能否独占写入，不结束同名进程，也不修改文件。
  try
    Stream := TFileStream.Create(Path, fmOpenReadWrite or fmShareExclusive);
    Stream.Free;
  except
    Result := True;
  end;
end;

function CheckInstallTarget: String;
var
  Folder, Version, Prefix: String;
begin
  Result := ReadInstallation(Folder, Version);
  if Result <> '' then Exit;
  if (Folder <> PreviousDir) or (Version <> PreviousVersion) or
     ((Folder <> '') and (CompareText(Folder, WizardDirValue) <> 0)) then begin
    Result := '安装状态已改变，请重新运行安装程序。';
    Exit;
  end;
  Prefix := AddBackslash(WizardDirValue);
  if (Folder = '') and (FileExists(Prefix + 'MoyuFlow.Desktop.exe') or
     FileExists(Prefix + 'Server\MoyuFlow.Server.exe')) then begin
    Result := '此目录已有未登记的 MoyuFlow 文件，请另选空目录，避免覆盖绿色版。';
    Exit;
  end;
  if FileBusy(Prefix + 'MoyuFlow.Desktop.exe') or
     FileBusy(Prefix + 'Server\MoyuFlow.Server.exe') then
    Result := '程序正在运行或文件被占用。请正常退出 MoyuFlow 及其后端，再重试。';
  if Result <> '' then Log('Blocked: ' + Result);
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := CheckInstallTarget;
  if Result <> '' then Exit;
  Result := PrepareRuntimes(NeedsRestart);
  // 联网安装依赖期间，用户可能再次启动了软件。
  if Result = '' then Result := CheckInstallTarget;
end;
