#!/usr/bin/env pwsh
<#
    Enforces .claude/instruction-limits.json: fails naming every file over the per-file limit.
#>
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
if (Test-Path 'variable:PSNativeCommandUseErrorActionPreference') {
    $PSNativeCommandUseErrorActionPreference = $false
}

$root = git rev-parse --show-toplevel
if ($LASTEXITCODE -ne 0) {
    Write-Output '::error::not inside a git repository'
    exit 1
}
Set-Location -LiteralPath $root

$limits = Get-Content -LiteralPath '.claude/instruction-limits.json' -Raw | ConvertFrom-Json
$limit = $limits.maxLinesPerFile

# `**/` stands for any number of directories, `*` for anything inside one segment.
$patterns = @($limits.globs | ForEach-Object {
        '^' + (([regex]::Escape($_) -replace '\\\*\\\*/', '(?:[^/]+/)*') -replace '\\\*', '[^/]*') + '$'
    })

# Tracked files plus new ones git would accept, so a rule file written but not yet committed counts.
$files = @(git -c core.quotePath=false ls-files --cached --others --exclude-standard | Sort-Object -Unique | Where-Object {
        $path = $_
        (Test-Path -LiteralPath $path -PathType Leaf) -and @($patterns | Where-Object { $path -match $_ }).Count -gt 0
    })
if ($files.Count -eq 0) {
    Write-Output '::error::no instruction files matched the configured globs'
    exit 1
}

$failed = $false
foreach ($file in $files) {
    $lines = @(Get-Content -LiteralPath $file).Count
    if ($lines -gt $limit) {
        $failed = $true
        Write-Output "::error::${file}: $lines lines, $($lines - $limit) over the limit of $limit"
    }
}

Write-Output "$($files.Count) instruction files, at most $limit lines each"
exit $(if ($failed) { 1 } else { 0 })
