function Get-ReleaseNumber([string]$Path) {
    $value = [IO.File]::ReadAllText($Path).Trim()
    if ($value -notmatch '^(0|[1-9][0-9]{0,4})$' -or [int]$value -gt 65534) {
        throw "Invalid version component in $Path"
    }
    return [int]$value
}

function Save-ReleaseNumber([string]$Path, [int]$Number) {
    # 在同一目录原子替换，避免中断时把计数文件截断为零。
    $temp = "$Path.$([guid]::NewGuid()).tmp"
    [IO.File]::WriteAllText($temp, "$Number`n")
    [IO.File]::Replace($temp, $Path, "$temp.bak")
    [IO.File]::Delete("$temp.bak")
}

function Get-VersionPrefix([string]$Root) {
    $props = [xml][IO.File]::ReadAllText((Join-Path $Root 'src/Directory.Build.props'))
    $prefix = [string]$props.Project.PropertyGroup.MoyuFlowVersion
    if ($prefix -notmatch '^(0|[1-9][0-9]{0,4})\.(0|[1-9][0-9]{0,4})\.(0|[1-9][0-9]{0,4})$' -or
        ($prefix.Split('.') | Where-Object { [int]$_ -gt 65534 })) {
        throw "Invalid MoyuFlowVersion: $prefix"
    }

    return $prefix
}

function New-ReleaseVersion([string]$Root, [string]$SharedCounter) {
    $prefix = Get-VersionPrefix $Root
    $localPath = Join-Path $Root 'build/last-build.txt'
    $counter = $localPath
    if ($SharedCounter) { $counter = (Get-Item -LiteralPath $SharedCounter -ErrorAction Stop).FullName }
    # 锁定独立文件，替换计数文件时锁仍然有效。共享目录不可用时禁止退回本地分配。
    $lock = [IO.FileStream]::new("$counter.lock", 'OpenOrCreate', 'ReadWrite', 'None', 1, 'DeleteOnClose')
    try {
        $last = [Math]::Max((Get-ReleaseNumber $localPath), (Get-ReleaseNumber $counter))
        if ($last -ge 65534) { throw 'Build number exhausted (65534)' }
        $next = $last + 1
        Save-ReleaseNumber $counter $next
        if ($counter -ne $localPath) { Save-ReleaseNumber $localPath $next }
        return [version]"$prefix.$next"
    }
    finally { $lock.Dispose() }
}
