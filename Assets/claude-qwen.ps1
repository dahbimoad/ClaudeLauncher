# Runs Claude Code on Qwen4 35B Uncensored through OpenUncensored's Anthropic-compatible API, billed to the
# user's prepaid OpenUncensored key, with the remaining balance in Claude Code's status line.
# Started by Claude Launcher in Qwen mode; also works by hand:
#   claude-qwen.ps1 -KeyFile <path to file holding the key> [any claude arguments, e.g. -p "hi"]
# Everything it changes is put back when Claude exits, so `claude` typed afterwards in the same tab
# is the normal Anthropic one again.
# No [Parameter()] attributes on purpose: they make this an advanced script, and PowerShell would then
# claim short claude flags like -p as its own common parameters instead of passing them through in $args.
param(
    [string]$KeyFile
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'claude-api-session.ps1')

$key = Read-ApiKeyFile $KeyFile
if (-not $key) {
    Write-Host "No OpenUncensored API key found in $KeyFile. Set it in Claude Launcher (switch to Qwen)." -ForegroundColor Red
    return
}

$modelSettingsFile = Join-Path $PSScriptRoot 'claude-qwen.settings.json'
$statusLineScript = Join-Path $PSScriptRoot 'qwen-statusline.ps1'
foreach ($required in $modelSettingsFile, $statusLineScript) {
    if (-not (Test-Path -LiteralPath $required)) {
        Write-Host "Missing $required. Reinstall Claude Launcher." -ForegroundColor Red
        return
    }
}

# The status line command needs absolute paths, which differ per PC, so the session settings are the shipped
# model settings plus a statusLine written next to the launcher's state. The key is not in it: the status line
# reads the key file named in CLAUDE_QWEN_KEY_FILE, which Claude Code passes on to it.
function New-SessionSettingsFile([string]$ModelSettingsFile, [string]$StatusLineScript) {
    # -Encoding UTF8: Windows PowerShell 5.1 would read the BOM-less file as ANSI and garble the "·" in the model names.
    $settings = Get-Content -LiteralPath $ModelSettingsFile -Raw -Encoding UTF8 | ConvertFrom-Json
    $shell = (Get-Process -Id $PID).Path
    $settings | Add-Member -NotePropertyName statusLine -NotePropertyValue ([ordered]@{
        type    = 'command'
        command = """$shell"" -NoProfile -ExecutionPolicy Bypass -File ""$StatusLineScript"""
        padding = 0
    })
    $sessionFile = Join-Path $env:APPDATA 'ClaudeLauncher\claude-qwen.session.settings.json'
    $null = New-Item -ItemType Directory -Force (Split-Path $sessionFile)
    [IO.File]::WriteAllText($sessionFile, ($settings | ConvertTo-Json -Depth 5), [Text.UTF8Encoding]::new($false))
    return $sessionFile
}

$sessionSettingsFile = New-SessionSettingsFile $modelSettingsFile $statusLineScript

Invoke-ClaudeOnProvider -ProviderName 'OpenUncensored' -Key $key -SessionSettingsFile $sessionSettingsFile `
    -Banner 'Claude Code on Qwen4 35B Uncensored · billed to your OpenUncensored key, not your Claude plan · balance in the status line' `
    -ExtraEnvironment @{ CLAUDE_QWEN_KEY_FILE = (Resolve-Path -LiteralPath $KeyFile).Path } -ClaudeArguments $args
