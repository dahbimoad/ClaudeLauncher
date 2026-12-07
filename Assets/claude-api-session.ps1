# Shared by claude-deepseek.ps1 and claude-qwen.ps1 (dot-sourced, never run on its own).
# Runs Claude Code for one session against another provider's Anthropic-compatible API, billed to that
# provider's key, and puts everything it changed back when Claude exits, so `claude` typed afterwards in
# the same tab is the normal Anthropic one again.

# Settings files can carry their own key or provider in "env" (or an apiKeyHelper), and those beat the
# environment set here: the session would then bill someone else. The session refuses to start instead.
$script:BillingOverrideNames = 'ANTHROPIC_AUTH_TOKEN', 'ANTHROPIC_API_KEY', 'CLAUDE_CODE_USE_BEDROCK', 'CLAUDE_CODE_USE_VERTEX', 'CLAUDE_CODE_USE_FOUNDRY'

function Read-ApiKeyFile([string]$KeyFile) {
    if ($KeyFile -and (Test-Path -LiteralPath $KeyFile)) { return (Get-Content -LiteralPath $KeyFile -Raw).Trim() }
    return ''
}

function Find-BillingOverride([string[]]$SettingsPaths) {
    foreach ($path in $SettingsPaths | Where-Object { Test-Path -LiteralPath $_ }) {
        $settings = Get-Content -LiteralPath $path -Raw | ConvertFrom-Json
        if ($settings.apiKeyHelper) { return "$path sets apiKeyHelper" }
        $found = $script:BillingOverrideNames | Where-Object { $settings.env -and $settings.env.PSObject.Properties.Name -contains $_ }
        if ($found) { return "$path sets $($found -join ', ') in ""env""" }
    }
    return $null
}

# /model starts on the settings file's Opus slot (the "Default" row with API billing) unless the caller picked a model.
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
# where another provider's model name would break Claude mode. Put the line back as it was before this session.
function Restore-SettingsModelLine([string]$Path, [string]$OriginalLine, [string]$ProviderName) {
    if (-not (Test-Path -LiteralPath $Path)) { return }
    $lines = [System.Collections.Generic.List[string]](Get-Content -LiteralPath $Path)
    $index = $lines.FindIndex({ param($line) $line -match '^\s*"model"\s*:' })
    if ($index -lt 0 -or $lines[$index] -eq $OriginalLine) { return }

    if ($OriginalLine) { $lines[$index] = $OriginalLine } else { $lines.RemoveAt($index) }
    $text = $lines -join "`n"
    try { $null = $text | ConvertFrom-Json }
    catch {
        Write-Host "Left $Path unchanged: removing the $ProviderName model line would not leave valid JSON. Check its ""model"" setting." -ForegroundColor Yellow
        return
    }
    [IO.File]::WriteAllText($Path, $text, [Text.UTF8Encoding]::new($false))
}

# Starts claude with the provider's endpoint and /model slots from $SessionSettingsFile, passed with --settings,
# which outranks the PC's own user and project settings. Only the key stays out of that file; anything that
# could send requests or bills elsewhere is cleared for the session. $ExtraEnvironment adds session-only variables.
function Invoke-ClaudeOnProvider {
    param(
        [string]$ProviderName,
        [string]$Key,
        [string]$SessionSettingsFile,
        [string]$Banner,
        [System.Collections.IDictionary]$ExtraEnvironment,
        [object[]]$ClaudeArguments
    )

    $environment = [ordered]@{
        ANTHROPIC_AUTH_TOKEN        = $Key
        ANTHROPIC_API_KEY           = $null  # an Anthropic key would take priority over the provider's key
        ANTHROPIC_MODEL             = $null  # the --model below decides the starting model
        ANTHROPIC_SMALL_FAST_MODEL  = $null  # old name of the Haiku slot, which the settings file maps
        CLAUDE_CODE_USE_BEDROCK     = $null
        CLAUDE_CODE_USE_VERTEX      = $null
        CLAUDE_CODE_USE_FOUNDRY     = $null
    }
    foreach ($name in $ExtraEnvironment.Keys) { $environment[$name] = $ExtraEnvironment[$name] }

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
        Write-Host "Not starting $ProviderName mode: $override, which would bill another account instead of your $ProviderName key. Remove it, or use Claude mode." -ForegroundColor Red
        return
    }

    $originalModelLine = Get-SettingsModelLine $settingsFile
    $previousEnvironment = Set-ProcessEnvironment $environment
    try {
        Write-Host $Banner -ForegroundColor Cyan
        $startingModel = Get-StartingModelArguments $ClaudeArguments
        & claude --settings $SessionSettingsFile @startingModel @ClaudeArguments
    }
    finally {
        $null = Set-ProcessEnvironment $previousEnvironment
        Restore-SettingsModelLine $settingsFile $originalModelLine $ProviderName
    }
}
