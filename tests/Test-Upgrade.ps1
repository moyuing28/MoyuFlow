param(
    [Parameter(Mandatory)][string]$Previous,
    [Parameter(Mandatory)][string]$Current
)
$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot
. "$repo/build/Installer.ps1"
. "$repo/build/TemporaryBuild.ps1"
$compiler = Find-InnoCompiler
$Previous = (Get-Item -LiteralPath $Previous).FullName
$Current = (Get-Item -LiteralPath $Current).FullName
$version = (Get-Item $Current).VersionInfo.FileVersion.Trim()
$key = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\MoyuFlow.Desktop_is1'
$machineKey = $key.Replace('HKCU:', 'HKLM:')
$menu = Join-Path ([Environment]::GetFolderPath('Programs')) 'MoyuFlow'
foreach ($path in $key,$machineKey,$menu) {
    if (Test-Path -LiteralPath $path) { throw "Existing installation: $path" }
}

Invoke-TemporaryBuild {
    param($root)
    $dest = "$root\升级 验证"
    function Invoke-SetupTest($exe, $folder, $case, $expected) {
        $log = "$root\$case.log"
        $args = "/CURRENTUSER /VERYSILENT /SUPPRESSMSGBOXES /NORESTART /TASKS=!desktopicon /DIR=`"$folder`" /LOG=`"$log`""
        $process = Start-Process $exe -ArgumentList $args -WindowStyle Hidden -Wait -PassThru
        if ($process.ExitCode -ne $expected -or
            ($expected -ne 0 -and !(Select-String -LiteralPath $log -SimpleMatch "Blocked:" -Quiet))) {
            Get-Content $log -Tail 12
            throw "$case returned $($process.ExitCode)"
        }
        Write-Host "$case passed"
    }
    # 历史安装包本身没有降级保护，使用当前脚本配合更低的版本号测试。
    $payload = New-Item -ItemType Directory "$root/payload"
    Set-Content "$payload/sample.txt" 'test'
    & $compiler /Q "/O$root" '/DReleaseVersion=0.1.0.0' "/DPayload=$payload" "/DChineseFile=$repo\artifacts\cache\ChineseSimplified.isl" "$repo\installer\MoyuFlow.iss"
    if ($LASTEXITCODE) { throw 'Compile failed' }
    try {
        Invoke-SetupTest $Previous $dest 'fresh' 0
        $server = "$dest\Server\MoyuFlow.Server.exe"
        $process = Start-Process $server -WindowStyle Hidden -PassThru
        try {
            Start-Sleep -Seconds 3
            if ($process.HasExited) { throw 'Server unavailable' }
            Invoke-SetupTest $Current $dest 'busy' 7
            if ($process.HasExited) { throw 'Server was stopped' }
        } finally {
            if (!$process.HasExited) { $process.Kill(); $process.WaitForExit() }
        }
        $sentinel = "$dest\sample.mfp"
        Set-Content $sentinel 'unchanged'
        Invoke-SetupTest $Current "$root\wrong" 'upgrade' 0
        $link = Join-Path $menu '卸载 MoyuFlow.lnk'
        $target = (New-Object -ComObject WScript.Shell).CreateShortcut($link).TargetPath
        if ($target -ne "$dest\unins000.exe") { throw 'Missing uninstall shortcut' }
        $busy = [IO.File]::Open($server, 'Open', 'Read', 'Read')
        try {
            $blocked = Start-Process $target -ArgumentList '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART' -WindowStyle Hidden -Wait -PassThru
            if ($blocked.ExitCode -eq 0 -or !(Test-Path $key)) { throw 'Uninstall was not blocked' }
            Write-Host 'Uninstall shortcut and busy check passed'
        } finally { $busy.Dispose() }
        if ((Test-Path "$root\wrong") -or (Get-ItemProperty $key).DisplayVersion -ne $version -or
            (Get-Item $server).VersionInfo.FileVersion -ne $version) { throw 'Upgrade mismatch' }
        # 只移走测试副本的入口页，验证同版能补回。
        $page = "$dest\Server\wwwroot\index.html"
        Rename-Item -LiteralPath $page -NewName 'saved.html'
        Invoke-SetupTest $Current $dest 'repair' 0
        if (!(Test-Path $page)) { throw 'Repair failed' }
        Invoke-SetupTest "$root\MoyuFlow-v0.1.0.0-Setup.exe" $dest 'downgrade' 1
        if ((Get-ItemProperty $key).DisplayVersion -ne $version -or (Get-Content $sentinel) -ne 'unchanged') {
            throw 'Version or data changed'
        }
    } finally {
        $uninstaller = "$dest\unins000.exe"
        if (Test-Path -LiteralPath $uninstaller) {
            $p = Start-Process $uninstaller -ArgumentList '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART' -WindowStyle Hidden -Wait -PassThru
            if ($p.ExitCode -ne 0 -or (Test-Path $key)) { throw 'Test uninstall failed' }
            if ((Test-Path $menu) -or (Test-Path $server) -or (Get-Content $sentinel) -ne 'unchanged') {
                throw 'Uninstall cleanup or project preservation failed'
            }
            Write-Host 'Uninstall cleanup and project preservation passed'
        }
    }
}
