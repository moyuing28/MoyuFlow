function Find-InnoCompiler {
    $command = Get-Command ISCC.exe -CommandType Application -ErrorAction SilentlyContinue
    if ($command) { return $command.Source }
    foreach ($folder in @("$env:LOCALAPPDATA\Programs", ${env:ProgramFiles(x86)}, $env:ProgramFiles)) {
        $exe = Join-Path $folder 'Inno Setup 6\ISCC.exe'
        if (Test-Path -LiteralPath $exe -PathType Leaf) { return $exe }
    }
    throw 'Install Inno Setup 6 (JRSoftware.InnoSetup) or add ISCC.exe to PATH.'
}

function Get-ChineseMessages([string]$Cache) {
    $file = Join-Path $Cache 'ChineseSimplified.isl'
    $url = 'https://raw.githubusercontent.com/jrsoftware/issrc/main/Files/Languages/ChineseSimplified.isl'
    $hash = 'E0B0B350E2245F3C5E65586DFE43D574F6E7F06F2261149ABA284954B3FC9A8D'
    # 上游更新后先核对译文与编译器兼容性，再更新摘要。
    if (!(Test-Path $file) -or (Get-FileHash $file).Hash -ne $hash) {
        Invoke-Checked curl.exe @('-fsSL','--retry','2','-o',"$file.part",$url)
        if ((Get-FileHash "$file.part").Hash -ne $hash) { throw 'ChineseSimplified.isl SHA256 mismatch' }
        Move-Item -LiteralPath "$file.part" -Destination $file -Force
    }
    return $file
}
