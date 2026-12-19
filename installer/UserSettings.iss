// 只处理已知设置及缓存，不递归删除 MoyuFlow 根目录或整个浏览器配置目录。
function IsLink(const Path: String): Boolean;
var
  Entry: TFindRec;
begin
  Result := True;
  if FindFirst(Path, Entry) then begin
    try
      Result := (Entry.Attributes and $400) <> 0;
    finally
      FindClose(Entry);
    end;
  end;
end;

function ClearCache(const Folder: String): Boolean;
var
  Entry: TFindRec;
  Path: String;
begin
  Result := True;
  if not DirExists(Folder) then Exit;
  if IsLink(Folder) then begin
    Result := False;
    Exit;
  end;
  if FindFirst(AddBackslash(Folder) + '*', Entry) then begin
    try
      repeat
        if (Entry.Name <> '.') and (Entry.Name <> '..') then begin
          Path := AddBackslash(Folder) + Entry.Name;
          // 不跟随目录联接或符号链接，即使误放在缓存内也保留工程文件。
          if ((Entry.Attributes and $400) <> 0) or (CompareText(ExtractFileExt(Path), '.mfp') = 0) then
            Result := False
          else if (Entry.Attributes and $10) <> 0 then begin
            if not ClearCache(Path) then Result := False;
          end else if not DeleteFile(Path) then Result := False;
        end;
      until not FindNext(Entry);
    finally
      FindClose(Entry);
    end;
  end;
  if Result then Result := RemoveDir(Folder);
end;

function ClearUserSettings(const Root: String): Boolean;
var
  Path: String;
  I: Integer;
  Caches: array[0..7] of String;
begin
  Result := True;
  if not DirExists(Root) then Exit;
  if IsLink(Root) then begin
    Result := False;
    Exit;
  end;
  Path := Root + '\window.json';
  if FileExists(Path) then begin
    if IsLink(Path) then Result := False
    else Result := DeleteFile(Path);
  end;
  Path := Root + '\WebView2';
  if not DirExists(Path) then Exit;
  if IsLink(Path) then begin Result := False; Exit; end;
  Path := Path + '\EBWebView';
  if not DirExists(Path) then Exit;
  if IsLink(Path) then begin Result := False; Exit; end;
  Path := Path + '\Default';
  if not DirExists(Path) then Exit;
  if IsLink(Path) then begin Result := False; Exit; end;
  Caches[0] := 'Local Storage';
  Caches[1] := 'Session Storage';
  Caches[2] := 'Cache';
  Caches[3] := 'Code Cache';
  Caches[4] := 'GPUCache';
  Caches[5] := 'DawnGraphiteCache';
  Caches[6] := 'DawnWebGPUCache';
  Caches[7] := 'blob_storage';
  for I := 0 to 7 do
    if not ClearCache(AddBackslash(Path) + Caches[I]) then Result := False;
end;
