#!/usr/bin/env pwsh
<#
    PreToolUse hook: denies Edit, MultiEdit, Write and NotebookEdit into .claude/**, docs/sdd/**,
    docs/product/vision.md and any CLAUDE.md unless the nearest git checkout above the file holds
    the flag file .claude/allow-meta-edits. A path outside any checkout is allowed.
    Reads the hook JSON on stdin. Exit 2 denies the call with the reason on stderr; exit 0
    allows it. Fails open: unparsable input or a tool call with no file path allows the call.
#>
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

try {
    $hook = [Console]::In.ReadToEnd() | ConvertFrom-Json
    $path = $null
    foreach ($name in 'file_path', 'notebook_path') {
        $property = $hook.tool_input.PSObject.Properties[$name]
        if ($property -and $property.Value) { $path = [string] $property.Value; break }
    }
    if (-not $path) { exit 0 }

    $base = if ($hook.PSObject.Properties['cwd'] -and $hook.cwd) { [string] $hook.cwd } else { (Get-Location).Path }
    $path = [System.IO.Path]::GetFullPath($path, $base)

    # The checkout is the nearest directory holding .git, a directory or a worktree's file.
    $checkout = [System.IO.Path]::GetDirectoryName($path)
    while ($checkout -and -not (Test-Path -LiteralPath (Join-Path $checkout '.git'))) {
        $checkout = [System.IO.Path]::GetDirectoryName($checkout)
    }
    if (-not $checkout) { exit 0 }

    $relative = [System.IO.Path]::GetRelativePath($checkout, $path) -replace '\\', '/'
    if ($relative -notmatch '(^|/)(\.claude/|docs/sdd/|docs/product/vision\.md$|CLAUDE\.md$)') { exit 0 }
    if (Test-Path -LiteralPath (Join-Path $checkout '.claude/allow-meta-edits')) { exit 0 }

    [Console]::Error.WriteLine(
        'CLAUDE.md, .claude/**, docs/sdd/** and docs/product/vision.md are owner-only. If the owner ' +
        'explicitly requested this change, run `touch .claude/allow-meta-edits`, retry the edit, and ' +
        'delete the flag afterwards. Otherwise ask the owner instead of editing (.claude/rules/instructions.md).')
    exit 2
}
catch {
    exit 0
}
