var
  Downloads: TDownloadWizardPage;
  Names, URLs, Hashes: array[0..2] of String;

procedure InitializeWizard;
begin
  Downloads := CreateDownloadPage('准备运行环境', '正在从微软下载缺少的运行组件…', nil);
  Downloads.ShowBaseNameInsteadOfUrl := True;
  Names[0] := 'WindowsDesktop-Runtime-10-x64';
  Names[1] := 'ASP.NET-Core-Runtime-10-x64';
  Names[2] := 'WebView2';
  #include "RuntimeSources.iss"
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  I, Code: Integer;
  FileName, Params: String;
begin
  Result := '';
  Downloads.Clear;
  for I := 0 to 2 do begin
    if RuntimeReady(I) then
      Log('Runtime present: ' + Names[I])
    else begin
      Log('Runtime missing: ' + Names[I]);
      if (I < 2) and not CanInstallDotNet then begin
        Result := '安装缺少的 .NET 组件需要管理员权限，请双击安装程序重新运行。';
        Exit;
      end;
      Downloads.Add(URLs[I], Names[I] + '.exe', Hashes[I]);
    end;
  end;

  if RuntimeReady(0) and RuntimeReady(1) and RuntimeReady(2) then Exit;
  Downloads.Show;
  try
    try
      // 全部下载并校验成功后才开始修改系统，减少断网导致的部分安装。
      Downloads.Download;
      for I := 0 to 2 do begin
        if RuntimeReady(I) then Continue;
        FileName := ExpandConstant('{tmp}\') + Names[I] + '.exe';
        if GetSHA256OfFile(FileName) <> Lowercase(Hashes[I]) then begin
          Result := Names[I] + ' 校验失败，已停止安装。';
          Exit;
        end;
        Downloads.SetText('正在安装运行组件，请稍候…', Names[I]);
        if I = 2 then Params := '/silent /install'
        else Params := '/install /quiet /norestart';
        if not RunRuntimeInstaller(FileName, Params, Code) then begin
          Result := Names[I] + ' 启动失败：' + SysErrorMessage(Code);
          Exit;
        end;
        Log(Names[I] + ' exit code: ' + IntToStr(Code));
        if (Code = 3010) or (Code = 1641) then begin
          NeedsRestart := True;
          Result := '请重启电脑后重新运行安装程序。';
          Exit;
        end;
        if not RuntimeReady(I) then begin
          Result := Names[I] + ' 安装后仍未检测到（返回码 ' + IntToStr(Code) + '）。请检查网络和权限后重试。';
          Exit;
        end;
      end;
    except
      if Downloads.AbortedByUser then Result := '已取消下载。'
      else Result := '运行环境准备失败，请检查网络或使用绿色离线版。' + #13#10 + GetExceptionMessage;
    end;
  finally
    Downloads.Hide;
  end;
end;
