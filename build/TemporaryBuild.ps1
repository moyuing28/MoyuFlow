# 每次独占随机子目录，正常结束和抛错时只清理本次创建的目录。
function Invoke-TemporaryBuild([scriptblock]$Action) {
    $repo = Split-Path $PSScriptRoot
    $temp = Join-Path $repo 'artifacts\temp'
    $name = [guid]::NewGuid().ToString('N')
    $path = Join-Path $temp $name
    foreach ($parent in @((Join-Path $repo 'artifacts'), $temp)) {
        if (!(Test-Path -LiteralPath $parent)) { New-Item -ItemType Directory -Path $parent | Out-Null }
        if ((Get-Item -LiteralPath $parent).Attributes -band [IO.FileAttributes]::ReparsePoint) {
            throw "Unexpected link: $parent"
        }
    }
    New-Item -ItemType Directory -Path $path | Out-Null
    try { & $Action $path }
    finally {
        $resolved = (Resolve-Path -LiteralPath $path).ProviderPath
        if ($resolved -ne (Join-Path $temp $name) -or
            ((Get-Item -LiteralPath $path).Attributes -band [IO.FileAttributes]::ReparsePoint) -or
            (Get-ChildItem -LiteralPath $path -Force -Recurse -Attributes ReparsePoint)) {
            throw "Refusing cleanup: $path"
        }
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}
