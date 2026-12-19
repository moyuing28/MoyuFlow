param([Parameter(Mandatory)][string]$Directory)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
. "$PSScriptRoot/../build/TemporaryBuild.ps1"
$Directory = (Resolve-Path -LiteralPath $Directory).ProviderPath
$summary = Get-Content -LiteralPath "$Directory/version.txt" -Raw
$records = $summary.Replace("`r", "").Trim() -split '\n\n'
if ($records.Count -ne 2) { throw 'Expected two edition records' }
$setup = ConvertFrom-StringData $records[0].Replace(': ', '=')
$portable = ConvertFrom-StringData $records[1].Replace(': ', '=')
foreach ($key in 'Version','Build time','Git','Platform') {
    if (!$setup[$key] -or $setup[$key] -ne $portable[$key]) { throw "Mismatch: $key" }
}
if ($setup.Edition -ne 'Setup' -or $portable.Edition -ne 'Portable') { throw 'Incorrect editions' }
$version = $setup.Version
$prefix = "$Directory/MoyuFlow-v$version"
if ((Get-Item -LiteralPath "$prefix-Setup.exe").VersionInfo.FileVersion.Trim() -ne $version) {
    throw 'Installer version mismatch'
}
$zip = [IO.Compression.ZipFile]::OpenRead("$prefix-Portable.zip")
try {
    Invoke-TemporaryBuild {
        param($root)
        foreach ($name in 'MoyuFlow.Desktop.exe','Server/MoyuFlow.Server.exe','version.txt','Server/wwwroot/index.html') {
            $entry = $zip.Entries | Where-Object { $_.FullName.Replace('\','/') -eq "MoyuFlow/$name" }
            if (!$entry -or !$entry.Length) { throw "Missing: $name" }
            $file = Join-Path $root (Split-Path $name -Leaf)
            [IO.Compression.ZipFileExtensions]::ExtractToFile($entry, $file)
            if ($name.EndsWith('.exe') -and (Get-Item $file).VersionInfo.FileVersion -ne $version) {
                throw "Version mismatch: $name"
            }
            if ($name -eq 'version.txt' -and (Get-Content $file -Raw).Replace("`r", "").Trim() -ne $records[1].Trim()) {
                throw 'Portable release record mismatch'
            }
        }
    }
} finally { $zip.Dispose() }
Write-Host "Release pair v$version passed"
