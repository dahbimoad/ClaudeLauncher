# Claude Code status line for Qwen mode: the user's own status line (from ~/.claude/settings.json), followed by
# the prepaid OpenUncensored balance. Claude Code runs it after every message with the session JSON on stdin.
# The key file comes from CLAUDE_QWEN_KEY_FILE, set by claude-qwen.ps1; the key itself is never printed.

$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [Text.UTF8Encoding]::new($false)
$sessionJson = [Console]::In.ReadToEnd()

# Claude Code refreshes the line often; asking OpenUncensored at most every 15 seconds keeps it fast.
$BalanceCacheFile = Join-Path $env:TEMP 'claude-qwen-balance.txt'
$BalanceMaxAge = [TimeSpan]::FromSeconds(15)
$BalanceEndpoint = 'https://api.openuncensored.com/v1/credits'

function Get-CachedBalance {
    if (-not (Test-Path -LiteralPath $BalanceCacheFile)) { return $null }
    $file = Get-Item -LiteralPath $BalanceCacheFile
    return [pscustomobject]@{
        Usd     = [double]::Parse((Get-Content -LiteralPath $BalanceCacheFile -Raw).Trim(), [Globalization.CultureInfo]::InvariantCulture)
        IsFresh = ((Get-Date) - $file.LastWriteTime) -lt $BalanceMaxAge
    }
}

function Request-Balance([string]$KeyFile) {
    $key = (Get-Content -LiteralPath $KeyFile -Raw).Trim()
    $answer = Invoke-RestMethod -Uri $BalanceEndpoint -Headers @{ Authorization = "Bearer $key" } -TimeoutSec 4
    $usd = [double]$answer.data.remaining_usd
    [IO.File]::WriteAllText($BalanceCacheFile, $usd.ToString([Globalization.CultureInfo]::InvariantCulture))
    return $usd
}

# Returns the balance text, or why it is unknown. A failed request falls back to the last known balance.
function Get-BalanceText {
    $keyFile = $env:CLAUDE_QWEN_KEY_FILE
    if (-not $keyFile -or -not (Test-Path -LiteralPath $keyFile)) { return 'balance: no key file' }

    $cached = Get-CachedBalance
    if ($cached -and $cached.IsFresh) { return Format-Balance $cached.Usd }
    try { return Format-Balance (Request-Balance $keyFile) }
    catch [System.Net.Http.HttpRequestException], [System.Net.WebException], [System.Threading.Tasks.TaskCanceledException] {
        if ($cached) { return "$(Format-Balance $cached.Usd) (offline)" }
        return 'balance: offline'
    }
}

function Format-Balance([double]$Usd) {
    $e = [char]27
    $color = if ($Usd -lt 0.25) { "$e[31m" } elseif ($Usd -lt 1) { "$e[33m" } else { "$e[32m" }
    return "OpenUncensored $color`$$($Usd.ToString('0.00', [Globalization.CultureInfo]::InvariantCulture)) left$e[0m"
}

# The user's own status line command, unless it is this script (which would call itself).
function Get-UserStatusLineCommand {
    $settingsFile = Join-Path $env:USERPROFILE '.claude\settings.json'
    if (-not (Test-Path -LiteralPath $settingsFile)) { return $null }
    $statusLine = (Get-Content -LiteralPath $settingsFile -Raw | ConvertFrom-Json).statusLine
    if (-not $statusLine -or $statusLine.type -ne 'command' -or $statusLine.command -match 'qwen-statusline\.ps1') { return $null }
    return $statusLine.command
}

# Runs it the way a shell would, with the same session JSON on stdin, and returns its output lines.
function Invoke-UserStatusLine([string]$Command) {
    $startInfo = [Diagnostics.ProcessStartInfo]::new('cmd.exe', "/d /s /c ""$Command""")
    $startInfo.UseShellExecute = $false
    $startInfo.RedirectStandardInput = $true
    $startInfo.RedirectStandardOutput = $true
    $startInfo.StandardOutputEncoding = [Text.UTF8Encoding]::new($false)
    $startInfo.CreateNoWindow = $true
    # Windows PowerShell 5.1 (.NET Framework) opens the child's stdin with Console.InputEncoding and writes its
    # BOM straight away; the child's JSON then no longer parses. A BOM-less UTF-8 input encoding prevents that.
    [Console]::InputEncoding = [Text.UTF8Encoding]::new($false)
    $process = [Diagnostics.Process]::Start($startInfo)
    $process.StandardInput.Write($sessionJson)
    $process.StandardInput.Close()
    $output = $process.StandardOutput.ReadToEnd()
    $process.WaitForExit()
    return @($output -split "`r?`n" | Where-Object { $_ -ne '' })
}

$balance = Get-BalanceText
$userCommand = Get-UserStatusLineCommand
# @() again: PowerShell unwraps a one-line result into a plain string, which cannot be indexed per line.
$lines = @(if ($userCommand) { Invoke-UserStatusLine $userCommand })

$separator = " $([char]27)[2m│$([char]27)[0m "
if ($lines.Count -eq 0) { $lines = @($balance) } else { $lines[-1] = "$($lines[-1])$separator$balance" }
[Console]::Out.Write(($lines -join "`n"))
