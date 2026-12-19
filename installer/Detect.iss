// 只接受稳定版 10.0.x，避免把预览版、其他主版本或 x86 当作已满足。
function HasFramework(const Framework: String): Boolean;
var
  Key, Version, Patch: String;
  Versions: TArrayOfString;
  I: Integer;
  Installed: Cardinal;
begin
  Result := False;
  Key := 'SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedfx\' + Framework;
  if not RegGetValueNames(HKLM32, Key, Versions) then Exit;
  for I := 0 to GetArrayLength(Versions) - 1 do begin
    Version := Versions[I];
    Patch := Copy(Version, 6, Length(Version));
    if (Copy(Version, 1, 5) = '10.0.') and (StrToIntDef(Patch, -1) >= 0) and
       RegQueryDWordValue(HKLM32, Key, Version, Installed) and (Installed = 1) then begin
      Result := True;
      Exit;
    end;
  end;
end;

function HasWebView(Root: Integer): Boolean;
var
  V: String;
  Packed: Int64;
begin
  Result := RegQueryStringValue(Root,
    'Software\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}',
    'pv', V) and StrToVersion(V, Packed) and (Packed > 0);
end;

function RuntimeReady(Index: Integer): Boolean;
begin
  case Index of
    0: Result := HasFramework('Microsoft.NETCore.App') and HasFramework('Microsoft.WindowsDesktop.App');
    1: Result := HasFramework('Microsoft.AspNetCore.App');
    // 全机安装不能依赖某一个用户的 WebView2。
    2: Result := HasWebView(HKLM32) or ((not IsAdminInstallMode) and HasWebView(HKCU));
  end;
end;

function CanInstallDotNet: Boolean;
begin
  Result := IsAdminInstallMode;
end;

function RunRuntimeInstaller(const FileName, Params: String; var Code: Integer): Boolean;
begin
  Result := Exec(FileName, Params, '', SW_HIDE, ewWaitUntilTerminated, Code);
end;
