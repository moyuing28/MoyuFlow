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
$version = '159.0.4402.72'
$cab = "$cache/$version.cab"
$url = 'https://msedge.sf.dl.delivery.mp.microsoft.com/filestreamingservice/files/79919857-ef64-47b5-8809-78bb08e2e537/Microsoft.WebView2.FixedVersionRuntime.159.0.4402.72.x64.cab'
$hash = '6B8A580170CDF6E49D984178564AB298D95069D57165627F623DA4B5A2D80192'
if (!(Test-Path $cab) -or (Get-FileHash $cab).Hash -ne $hash) {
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
$out = "$stage/MoyuFlow"
. "$PSScriptRoot/build/ReleaseVersion.ps1"
$release = New-ReleaseVersion $PSScriptRoot $env:MOYUFLOW_BUILD_COUNTER
Write-Host "MoyuFlow v$release"
$common = @('-c','Release','-r','win-x64','--self-contained','true','-p:DebugType=None','-p:DebugSymbols=false',"-p:MoyuFlowBuild=$($release.Revision)")
if (!(Test-Path 'src/MoyuFlow.Web/node_modules/.bin/vite.cmd')) {
    Invoke-Checked npm.cmd @('--prefix','src/MoyuFlow.Web','ci')
}
Invoke-Checked dotnet (@('publish','src/MoyuFlow.Desktop','-o',$out) + $common)
Invoke-Checked dotnet (@('publish','src/MoyuFlow.Server','-o',"$out/Server",'-p:IsTransformWebConfigDisabled=true') + $common)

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
foreach ($name in 'MoyuFlow.Desktop.exe','coreclr.dll','WebView2Loader.dll','Server/MoyuFlow.Server.exe','Server/coreclr.dll','Server/wwwroot/index.html') {
    if (!(Test-Path "$out/$name")) { throw "Missing $name" }
}
foreach ($exe in 'MoyuFlow.Desktop.exe','Server/MoyuFlow.Server.exe') {
    if ((Get-Item "$out/$exe").VersionInfo.FileVersion -ne $release.ToString()) {
        throw "Expected v$release in $exe"
    }
}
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

$delivery = New-Item -ItemType Directory "$stage/delivery"
@"
Version: $release
Build time: $($started.ToString('o'))
Git: $commit
Platform: win-x64
Edition: Portable
WebView2: $version
"@ | Set-Content "$delivery/version.txt" -Encoding UTF8
Copy-Item "$delivery/version.txt" "$out/version.txt"
$zip = "$delivery/MoyuFlow-v$release-Portable.zip"
Write-Host 'Creating ZIP ...'
[IO.Compression.ZipFile]::CreateFromDirectory($out,"$zip.part",[IO.Compression.CompressionLevel]::Fastest,$true)
Move-Item -LiteralPath "$zip.part" -Destination $zip
$releases = New-Item -ItemType Directory -Force "$base/releases"
$destination = Join-Path $releases.FullName ($started.ToString('yyyyMMdd-HHmmss'))
[IO.Directory]::Move($delivery.FullName, $destination)
Write-Host (Join-Path $destination (Split-Path $zip -Leaf))
}
