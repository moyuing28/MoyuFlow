$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot
. "$repo/build/ReleaseVersion.ps1"
. "$repo/build/TemporaryBuild.ps1"
Invoke-TemporaryBuild { param($root)
New-Item -ItemType Directory "$root/src","$root/build" | Out-Null
Copy-Item "$repo/src/Directory.Build.props" "$root/src"
$localPath = "$root/build/last-build.txt"
$shared = "$root/shared.txt"
[IO.File]::WriteAllText($localPath, '0')
$first = New-ReleaseVersion $root
if ($first.Revision -ne 1 -or (New-ReleaseVersion $root).Revision -ne 2) { throw 'Increment failed' }
[IO.File]::WriteAllText($shared, '12')
if ((New-ReleaseVersion $root $shared).Revision -ne 13 -or (Get-ReleaseNumber $localPath) -ne 13) { throw 'Sync failed' }
[IO.File]::WriteAllText($localPath, '0')
if ((New-ReleaseVersion $root $shared).Revision -ne 14) { throw 'Handoff failed' }
function Assert-Rejected([string]$path) {
    try { New-ReleaseVersion $root $path }
    catch { return }
    throw "Expected rejection: $path"
}
$busy = [IO.File]::Open("$shared.lock",'OpenOrCreate','ReadWrite','None')
try { Assert-Rejected $shared } finally { $busy.Dispose() }
Assert-Rejected "$root/missing"
foreach ($value in '','-1','abc','65534','65535') {
    [IO.File]::WriteAllText($shared,$value)
    Assert-Rejected $shared
}
if ((Get-ReleaseNumber $localPath) -ne 14) { throw 'Unexpected reservation' }
Write-Host 'Release version tests passed'
}
