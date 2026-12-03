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

# Claude Code's /model menu only lists its own slots; with API billing "Default" is the Opus slot.
# Each slot is pointed at a DeepSeek model and given a readable name. Real Fable/Opus cannot run on DeepSeek.
$deepSeekEnvironment = [ordered]@{
    ANTHROPIC_BASE_URL                         = 'https://api.deepseek.com/anthropic'
    ANTHROPIC_AUTH_TOKEN                       = $key
    ANTHROPIC_API_KEY                          = $null   # an Anthropic key here would take priority over DeepSeek's
    ANTHROPIC_MODEL                            = 'opus'  # alias of the Flash slot below; no unnamed "Custom model" row

    ANTHROPIC_DEFAULT_OPUS_MODEL               = 'deepseek-flash[1m]'
    ANTHROPIC_DEFAULT_OPUS_MODEL_NAME          = 'DeepSeek V4.1 Flash'
    ANTHROPIC_DEFAULT_OPUS_MODEL_DESCRIPTION   = 'Everyday work, cheapest · $0.15/$0.60 off-peak, $0.30/$1.20 peak'

    ANTHROPIC_DEFAULT_SONNET_MODEL             = 'deepseek-v4-pro[1m]'
    ANTHROPIC_DEFAULT_SONNET_MODEL_NAME        = 'DeepSeek V4 Pro'
    ANTHROPIC_DEFAULT_SONNET_MODEL_DESCRIPTION = 'Hard tasks Flash gets stuck on · $0.66/$1.98 off-peak, $1.32/$3.96 peak'

    ANTHROPIC_DEFAULT_HAIKU_MODEL              = 'deepseek-flash'
    ANTHROPIC_DEFAULT_HAIKU_MODEL_NAME         = 'DeepSeek V4.1 Flash (short memory)'
    ANTHROPIC_DEFAULT_HAIKU_MODEL_DESCRIPTION  = 'Same model, smaller context · quick background steps'

    ANTHROPIC_DEFAULT_FABLE_MODEL              = 'deepseek-v4-pro[1m]'
    ANTHROPIC_DEFAULT_FABLE_MODEL_NAME         = 'DeepSeek V4 Pro (same as Pro)'
    ANTHROPIC_DEFAULT_FABLE_MODEL_DESCRIPTION  = 'Not real Fable. For Fable/Opus use Claude mode'

    CLAUDE_CODE_SUBAGENT_MODEL                 = 'deepseek-flash'
    CLAUDE_CODE_EFFORT_LEVEL                   = 'high'
    CLAUDE_CODE_AUTO_COMPACT_WINDOW            = '786432'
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

$settingsFile = Join-Path $HOME '.claude\settings.json'
$originalModelLine = Get-SettingsModelLine $settingsFile
$previousEnvironment = Set-ProcessEnvironment $deepSeekEnvironment
try {
    Write-Host 'Claude Code on DeepSeek · billed to your DeepSeek key, not your Claude plan · off-peak is half price' -ForegroundColor Cyan
    & claude @args
}
finally {
    $null = Set-ProcessEnvironment $previousEnvironment
    Restore-SettingsModelLine $settingsFile $originalModelLine
}
