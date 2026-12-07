# Runs Claude Code against DeepSeek's Anthropic-compatible API, billed to the user's DeepSeek key.
# Started by Claude Launcher in DeepSeek mode; also works by hand:
#   claude-deepseek.ps1 -KeyFile <path to file holding the key> [any claude arguments, e.g. -p "hi"]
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
    Write-Host "No DeepSeek API key found in $KeyFile. Set it in Claude Launcher (switch to DeepSeek)." -ForegroundColor Red
    return
}

# The DeepSeek endpoint and the /model slot mapping live in claude-deepseek.settings.json next to this script,
# so a model or env setting left on another PC cannot change which DeepSeek models run. With API billing the
# /model "Default" row is the Opus slot, so that slot holds Flash (the cheapest) and the Sonnet slot holds Pro.
$sessionSettingsFile = Join-Path $PSScriptRoot 'claude-deepseek.settings.json'
if (-not (Test-Path -LiteralPath $sessionSettingsFile)) {
    Write-Host "Missing $sessionSettingsFile. Reinstall Claude Launcher." -ForegroundColor Red
    return
}

Invoke-ClaudeOnProvider -ProviderName 'DeepSeek' -Key $key -SessionSettingsFile $sessionSettingsFile `
    -Banner 'Claude Code on DeepSeek · billed to your DeepSeek key, not your Claude plan · off-peak is half price' `
    -ExtraEnvironment @{} -ClaudeArguments $args
