$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/../build/TemporaryBuild.ps1"

foreach ($fail in $false, $true) {
    $result = @{}
    try {
        Invoke-TemporaryBuild {
            param($root)
            $result.Path = $root
            Set-Content "$root/test.txt" 'temporary'
            if ($fail) { throw 'Simulated failure' }
        }
        if ($fail) { throw 'Expected failure was swallowed' }
    }
    catch {
        if (!$fail -or $_.Exception.Message -ne 'Simulated failure') { throw }
    }
    if (!$result.Path -or (Test-Path -LiteralPath $result.Path)) { throw 'Cleanup failed' }
}
Write-Host 'Temporary build tests passed'
