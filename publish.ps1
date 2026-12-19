param([ValidateSet('Portable','Setup','Both','Menu')][string]$Edition = 'Portable')
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
Add-Type -AssemblyName System.IO.Compression.FileSystem

function Invoke-Checked([string]$Program, [string[]]$Arguments) {
    & $Program @Arguments
    if ($LASTEXITCODE -ne 0) { throw "$Program failed ($LASTEXITCODE)" }
}

# 每次使用新目录，防止上次发布的静态资源或本机配置混入压缩包。
$base = Join-Path $PSScriptRoot 'artifacts'
$cache = New-Item -ItemType Directory -Force "$base/cache"
. "$PSScriptRoot/build/ReleaseVersion.ps1"
$interactive = $Edition -eq 'Menu'
if ($interactive) {
    $last = Get-ReleaseNumber "$PSScriptRoot/build/last-build.txt"
    if ($env:MOYUFLOW_BUILD_COUNTER) {
        $last = [Math]::Max($last, (Get-ReleaseNumber $env:MOYUFLOW_BUILD_COUNTER))
    }
    Write-Host "========== MoyuFlow 软件发布工具 =========="
    Write-Host "基础版本 v$(Get-VersionPrefix $PSScriptRoot)    已分配构建号 $last"
    Write-Host '[1] 绿色离线版'
    Write-Host '[2] 标准安装版'
    Write-Host '[3] 同时生成绿色版和安装版'
    Write-Host '[0] 退出'
    do {
        $choice = Read-Host '请选择 (0-3)'
        if ($null -eq $choice -or $choice -eq '0') { return }
    } until ($choice -match '^[123]$')
    $Edition = @('Portable','Setup','Both')[[int]$choice - 1]
}
if ($Edition -ne 'Portable') {
    . "$PSScriptRoot/build/Installer.ps1"
    $compiler = Find-InnoCompiler
    $language = Get-ChineseMessages $cache.FullName
}
$version = '159.0.4402.72'
$cab = "$cache/$version.cab"
$url = 'https://msedge.sf.dl.delivery.mp.microsoft.com/filestreamingservice/files/79919857-ef64-47b5-8809-78bb08e2e537/Microsoft.WebView2.FixedVersionRuntime.159.0.4402.72.x64.cab'
$hash = '6B8A580170CDF6E49D984178564AB298D95069D57165627F623DA4B5A2D80192'
if ($Edition -ne 'Setup' -and (!(Test-Path $cab) -or (Get-FileHash $cab).Hash -ne $hash)) {
    Invoke-Checked curl.exe @('-fL','--retry','2','-o',"$cab.part",$url)
    if ((Get-FileHash "$cab.part").Hash -ne $hash) { throw 'WebView2 SHA256 mismatch' }
    Move-Item -LiteralPath "$cab.part" -Destination $cab -Force
}

. "$PSScriptRoot/build/TemporaryBuild.ps1"
$started = Get-Date
$commit = 'unknown'
if (Get-Command git -ErrorAction SilentlyContinue) {
    $head = git rev-parse --verify HEAD 2>$null
    if ($LASTEXITCODE -eq 0) {
        $commit = $head
        if (git status --porcelain --untracked-files=normal) { $commit += ' (modified)' }
    }
}
Invoke-TemporaryBuild { param($stage)
    # 一次发布只预留一个编号，所有目标成功后再整体交付。
    $release = New-ReleaseVersion $PSScriptRoot $env:MOYUFLOW_BUILD_COUNTER
    Write-Host "MoyuFlow v$release"
    if (!(Test-Path 'src/MoyuFlow.Web/node_modules/.bin/vite.cmd')) {
        Invoke-Checked npm.cmd @('--prefix','src/MoyuFlow.Web','ci')
    }
    $delivery = New-Item -ItemType Directory "$stage/delivery"
    $targets = if ($Edition -eq 'Both') { 'Setup','Portable' } else { $Edition }
    $webRoot = $null
    foreach ($target in $targets) {
        Write-Host "Building $target ..."
        $portable = $target -eq 'Portable'
        $out = "$stage/$target/MoyuFlow"
        $common = @('-c','Release','-r','win-x64','--self-contained',$portable.ToString().ToLowerInvariant(),'-p:DebugType=None','-p:DebugSymbols=false',"-p:MoyuFlowBuild=$($release.Revision)")
        Invoke-Checked dotnet (@('publish','src/MoyuFlow.Desktop','-o',$out) + $common)
        if ($webRoot) { $common += '-p:ReusePublishedVue=true' }
        Invoke-Checked dotnet (@('publish','src/MoyuFlow.Server','-o',"$out/Server",'-p:IsTransformWebConfigDisabled=true') + $common)
        # 第二个发行包直接复制第一个包的前端快照，避免重复构建。
        if ($webRoot) {
            Copy-Item -LiteralPath $webRoot -Destination "$out/Server" -Recurse -Force
        }
        $webRoot = "$out/Server/wwwroot"
        # 只允许发布所需的运行文件、两个应用的运行清单及 Vue 构建资源。
        foreach ($file in Get-ChildItem $out -Recurse -File) {
            $relative = $file.FullName.Substring($out.Length + 1).Replace('\','/')
            if ($relative -in 'Server/appsettings.json','Server/appsettings.Development.json' -or
                $relative -match '^Microsoft\.Web\.WebView2\.\w+\.xml$') {
                Remove-Item -LiteralPath $file.FullName
                continue
            }
            if ($relative -notmatch '^(MoyuFlow\.Desktop\.exe|Server/MoyuFlow\.Server\.exe|(Server/)?createdump\.exe|(.+/)?[^/]+\.dll|(Server/)?MoyuFlow\.(Desktop|Server)\.(deps|runtimeconfig|staticwebassets\.endpoints)\.json|Server/wwwroot/(index\.html|assets/[^/]+\.(css|js)))$') {
                throw "Unexpected file: $relative"
            }
        }
        $required = @('MoyuFlow.Desktop.exe','WebView2Loader.dll','Server/MoyuFlow.Server.exe','Server/wwwroot/index.html')
        if ($portable) { $required += 'coreclr.dll','Server/coreclr.dll' }
        foreach ($name in $required) {
            if (!(Test-Path "$out/$name")) { throw "Missing $name" }
        }
        foreach ($exe in 'MoyuFlow.Desktop.exe','Server/MoyuFlow.Server.exe') {
            if ((Get-Item "$out/$exe").VersionInfo.FileVersion -ne $release.ToString()) {
                throw "Expected v$release in $exe"
            }
        }
        $runtimeVersion = if ($portable) { $version } else { 'system' }
        @"
Version: $release
Build time: $($started.ToString('o'))
Git: $commit
Platform: win-x64
Edition: $target
WebView2: $runtimeVersion
"@ | Set-Content "$out/version.txt" -Encoding UTF8
        if (Test-Path "$delivery/version.txt") {
            Add-Content "$delivery/version.txt" -Value '' -Encoding UTF8
        }
        Get-Content "$out/version.txt" | Add-Content "$delivery/version.txt" -Encoding UTF8
        if ($portable) {
            Write-Host 'Extracting WebView2 ...'
            $unpack = New-Item -ItemType Directory "$stage/unpack"
            Invoke-Checked expand.exe @('-F:*',(Get-Item $cab).FullName,$unpack.FullName) | Out-Null
            $runtime = (Get-ChildItem $unpack -Recurse -Filter msedgewebview2.exe -File).DirectoryName
            if (!(Test-Path "$runtime/msedgewebview2.exe")) { throw 'Missing WebView2 executable' }
            Move-Item -LiteralPath $runtime -Destination "$out/WebView2Runtime"
            @"
MoyuFlow v$release Windows x64 离线演示版
完整解压到本地可写目录，双击 MoyuFlow.Desktop.exe。请勿直接在压缩包内运行。
仅监听本机 127.0.0.1:5180。车辆为静态示意，无实车连接。
右上角关闭后按提示输入密码并确认。请保留 Server 和 WebView2Runtime 目录。
随包 WebView2 $version
"@ | Set-Content "$out/offline.txt" -Encoding UTF8
            $zip = "$delivery/MoyuFlow-v$release-Portable.zip"
            Write-Host 'Creating ZIP ...'
            [IO.Compression.ZipFile]::CreateFromDirectory($out,"$zip.part",[IO.Compression.CompressionLevel]::Fastest,$true)
            Move-Item -LiteralPath "$zip.part" -Destination $zip
        } else {
            Invoke-Checked $compiler @('/Q',"/O$delivery","/DReleaseVersion=$release","/DPayload=$out","/DChineseFile=$language","$PSScriptRoot/installer/MoyuFlow.iss")
            $setup = Get-Item "$delivery/MoyuFlow-v$release-Setup.exe"
            if ($setup.VersionInfo.FileVersion.TrimEnd() -ne $release.ToString() -or
                [version]('{0}.{1}.{2}.{3}' -f $setup.VersionInfo.FileMajorPart, $setup.VersionInfo.FileMinorPart, $setup.VersionInfo.FileBuildPart, $setup.VersionInfo.FilePrivatePart) -ne $release) { throw 'Setup version mismatch' }
        }
    }
    $releases = New-Item -ItemType Directory -Force "$base/releases"
    $destination = Join-Path $releases.FullName ($started.ToString('yyyyMMdd-HHmmss'))
    [IO.Directory]::Move($delivery.FullName, $destination)
    Write-Host "发布完成：$destination"
}
if ($interactive) { [void](Read-Host '按回车键关闭') }
