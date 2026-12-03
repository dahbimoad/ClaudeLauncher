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

$key = if ($KeyFile -and (Test-Path -LiteralPath $KeyFile)) { (Get-Content -LiteralPath $KeyFile -Raw).Trim() } else { '' }
if (-not $key) {
    Write-Host "No DeepSeek API key found in $KeyFile. Set it in Claude Launcher (switch to DeepSeek)." -ForegroundColor Red
    return
}

# The DeepSeek endpoint and the /model slot mapping live in claude-deepseek.settings.json next to this script.
# It is passed with --settings, which outranks the PC's own user and project settings, so a model or env
# setting left on another PC cannot change which DeepSeek models run. With API billing the /model "Default"
# row is the Opus slot, so that slot holds Flash (the cheapest) and the Sonnet slot holds Pro.
$sessionSettingsFile = Join-Path $PSScriptRoot 'claude-deepseek.settings.json'
if (-not (Test-Path -LiteralPath $sessionSettingsFile)) {
    Write-Host "Missing $sessionSettingsFile. Reinstall Claude Launcher." -ForegroundColor Red
    return
}

# Only the key stays out of that file. Anything that could send requests or bills elsewhere is cleared.
$deepSeekEnvironment = [ordered]@{
    ANTHROPIC_AUTH_TOKEN        = $key
    ANTHROPIC_API_KEY           = $null  # an Anthropic key would take priority over the DeepSeek key
    ANTHROPIC_MODEL             = $null  # the --model below decides the starting model
    ANTHROPIC_SMALL_FAST_MODEL  = $null  # old name of the Haiku slot, which the settings file maps
    CLAUDE_CODE_USE_BEDROCK     = $null
    CLAUDE_CODE_USE_VERTEX      = $null
    CLAUDE_CODE_USE_FOUNDRY     = $null
}

# Settings files can carry their own key or provider in "env" (or an apiKeyHelper), and those beat the
# environment set here: the session would then bill someone else. Refuse to start instead.
$billingOverrideNames = 'ANTHROPIC_AUTH_TOKEN', 'ANTHROPIC_API_KEY', 'CLAUDE_CODE_USE_BEDROCK', 'CLAUDE_CODE_USE_VERTEX', 'CLAUDE_CODE_USE_FOUNDRY'

function Find-BillingOverride([string[]]$SettingsPaths) {
    foreach ($path in $SettingsPaths | Where-Object { Test-Path -LiteralPath $_ }) {
        $settings = Get-Content -LiteralPath $path -Raw | ConvertFrom-Json
        if ($settings.apiKeyHelper) { return "$path sets apiKeyHelper" }
        $found = $billingOverrideNames | Where-Object { $settings.env -and $settings.env.PSObject.Properties.Name -contains $_ }
        if ($found) { return "$path sets $($found -join ', ') in ""env""" }
    }
    return $null
}

# /model starts on DeepSeek V4.1 Flash unless the caller picked a model themselves.
function Get-StartingModelArguments([object[]]$ClaudeArguments) {
    if ($ClaudeArguments | Where-Object { "$_" -match '^--model(=|$)' }) { return @() }
    return @('--model', 'opus')
}

function Set-ProcessEnvironment([System.Collections.IDictionary]$Values) {
    $previous = @{}
    foreach ($name in $Values.Keys) {
        $previous[$name] = [Environment]::GetEnvironmentVariable($name, 'Process')
        [Environment]::SetEnvironmentVariable($name, $Values[$name], 'Process')
    }
    return $previous
}

function Get-SettingsModelLine([string]$Path) {
    if (-not (Test-Path -LiteralPath $Path)) { return $null }
    return Get-Content -LiteralPath $Path | Where-Object { $_ -match '^\s*"model"\s*:' } | Select-Object -First 1
}

# Picking a model in /model and pressing Enter saves it into the shared ~/.claude/settings.json,
# where a DeepSeek model name would break Claude mode. Put the line back as it was before this session.
function Restore-SettingsModelLine([string]$Path, [string]$OriginalLine) {
    if (-not (Test-Path -LiteralPath $Path)) { return }
    $lines = [System.Collections.Generic.List[string]](Get-Content -LiteralPath $Path)
    $index = $lines.FindIndex({ param($line) $line -match '^\s*"model"\s*:' })
    if ($index -lt 0 -or $lines[$index] -eq $OriginalLine) { return }

    if ($OriginalLine) { $lines[$index] = $OriginalLine } else { $lines.RemoveAt($index) }
    $text = $lines -join "`n"
    try { $null = $text | ConvertFrom-Json }
    catch {
        Write-Host "Left $Path unchanged: removing the DeepSeek model line would not leave valid JSON. Check its ""model"" setting." -ForegroundColor Yellow
        return
    }
    [IO.File]::WriteAllText($Path, $text, [Text.UTF8Encoding]::new($false))
}

# Claude Code finds ~/.claude through USERPROFILE, so read and restore the same files it uses.
$claudeHome = Join-Path $env:USERPROFILE '.claude'
$settingsFile = Join-Path $claudeHome 'settings.json'
$override = Find-BillingOverride @(
    $settingsFile
    (Join-Path $claudeHome 'settings.local.json')
    (Join-Path (Get-Location) '.claude\settings.json')
    (Join-Path (Get-Location) '.claude\settings.local.json')
)
if ($override) {
    Write-Host "Not starting DeepSeek mode: $override, which would bill another account instead of your DeepSeek key. Remove it, or use Claude mode." -ForegroundColor Red
    return
}

$originalModelLine = Get-SettingsModelLine $settingsFile
$previousEnvironment = Set-ProcessEnvironment $deepSeekEnvironment
try {
    Write-Host 'Claude Code on DeepSeek · billed to your DeepSeek key, not your Claude plan · off-peak is half price' -ForegroundColor Cyan
    $startingModel = Get-StartingModelArguments $args
    & claude --settings $sessionSettingsFile @startingModel @args
}
finally {
    $null = Set-ProcessEnvironment $previousEnvironment
    Restore-SettingsModelLine $settingsFile $originalModelLine
}
