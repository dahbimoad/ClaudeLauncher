using System.Diagnostics;
using System.IO;

namespace ClaudeLauncher;

/// <summary>Starts Claude Code or Codex in a Windows Terminal tab, by default inside the terminal window already open.</summary>
public static class TerminalLauncher
{
    // "-w 0" is wt's "most recently used window": the tab lands in the terminal already open, or a new window if none is.
    private const string CurrentWindow = "0";

    // PowerShell 7 when installed, otherwise the Windows PowerShell that ships with every Windows 10/11.
    private static readonly string[] ShellCandidates = ["pwsh.exe", "powershell.exe"];

    // Ships next to ClaudeLauncher.exe; points Claude Code at DeepSeek for one session and restores everything after.
    private static readonly string DeepSeekScript = Path.Combine(AppContext.BaseDirectory, "claude-deepseek.ps1");

    // Same idea for Qwen4 Uncensored on OpenUncensored, plus a status line with the prepaid balance.
    private static readonly string QwenScript = Path.Combine(AppContext.BaseDirectory, "claude-qwen.ps1");

    public static void OpenInCurrentWindow(ProjectEntry project, LaunchMode mode) => Start(project, CurrentWindow, mode);

    public static void OpenInNewWindow(ProjectEntry project, LaunchMode mode) => Start(project, "new", mode);

    private static void Start(ProjectEntry project, string windowTarget, LaunchMode mode)
    {
        var shell = ResolveShell();
        var startInfo = new ProcessStartInfo("wt.exe") { UseShellExecute = false };
        foreach (var arg in new[]
                 {
                     "-w", windowTarget,
                     "new-tab",
                     "--title", TabTitle(project, mode),
                     "--suppressApplicationTitle",
                     "-d", project.FolderPath,
                     shell, "-NoExit",
                 }.Concat(AgentCommand(mode)))
        {
            startInfo.ArgumentList.Add(arg);
        }
        RemoveInheritedClaudeSessionMarkers(startInfo);

        Log.Info($"Launching '{project.Name}' ({mode}): wt.exe {string.Join(' ', startInfo.ArgumentList.Select(Quote))}");
        using var process = Process.Start(startInfo);
        Log.Info($"wt.exe started (pid {process?.Id.ToString() ?? "none"})");
    }

    private static string TabTitle(ProjectEntry project, LaunchMode mode) => mode switch
    {
        LaunchMode.Claude => project.Name,
        LaunchMode.DeepSeek => $"{project.Name} · DeepSeek",
        LaunchMode.Qwen => $"{project.Name} · Qwen",
        LaunchMode.Codex => $"{project.Name} · Codex",
        _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, null),
    };

    // The key travels as a file path, never as a value, so it stays out of the command line and the log.
    // Bypass applies to this one process only: Windows PowerShell's default policy would refuse to run the script.
    private static string[] AgentCommand(LaunchMode mode) => mode switch
    {
        LaunchMode.Claude => ["-Command", "claude"],
        LaunchMode.DeepSeek => KeyedScriptCommand(DeepSeekScript, ApiKey.DeepSeek),
        LaunchMode.Qwen => KeyedScriptCommand(QwenScript, ApiKey.OpenUncensored),
        LaunchMode.Codex => ["-Command", CodexCommand],
        _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, null),
    };

    private static string[] KeyedScriptCommand(string script, ApiKey key) => File.Exists(script)
        ? ["-ExecutionPolicy", "Bypass", "-File", script, "-KeyFile", key.FilePath]
        : throw new FileNotFoundException($"The {key.ModeLabel} launch script is missing from the app folder.", script);

    // Codex is often missing on a fresh PC; say how to install it instead of PowerShell's "not recognized" error.
    private const string CodexCommand =
        "if (Get-Command codex -ErrorAction SilentlyContinue) { codex } " +
        "else { Write-Host 'Codex CLI is not installed. Install it with: npm install -g @openai/codex  (then run codex once to log in)' -ForegroundColor Red }";

    // When the launcher itself was started from inside a Claude Code session, it inherits that session's markers
    // (CLAUDECODE, CLAUDE_CODE_CHILD_SESSION, ...). Passed on to the new tab, they make Claude treat it as a child
    // session and turn transcript saving off. Variables the user set on purpose (User/Machine scope) are kept.
    private static void RemoveInheritedClaudeSessionMarkers(ProcessStartInfo startInfo)
    {
        var markers = startInfo.Environment.Keys
            .Where(name => name.Equals("CLAUDECODE", StringComparison.OrdinalIgnoreCase)
                           || name.Equals("CLAUDE_PID", StringComparison.OrdinalIgnoreCase)
                           || name.StartsWith("CLAUDE_CODE_", StringComparison.OrdinalIgnoreCase))
            .Where(name => Environment.GetEnvironmentVariable(name, EnvironmentVariableTarget.User) is null
                           && Environment.GetEnvironmentVariable(name, EnvironmentVariableTarget.Machine) is null)
            .ToList();

        foreach (var name in markers)
        {
            startInfo.Environment.Remove(name);
        }
        if (markers.Count > 0)
        {
            Log.Info($"Removed inherited Claude session variables: {string.Join(", ", markers)}");
        }
    }

    private static string ResolveShell()
    {
        var pathDirectories = (Environment.GetEnvironmentVariable("PATH") ?? "")
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries);

        foreach (var shell in ShellCandidates)
        {
            var found = pathDirectories.Select(dir => Path.Combine(dir, shell)).FirstOrDefault(File.Exists);
            if (found is not null)
            {
                Log.Info($"Shell resolved: {found}");
                return found;
            }
            Log.Info($"Shell not on PATH: {shell}");
        }

        throw new FileNotFoundException($"Neither {string.Join(" nor ", ShellCandidates)} was found on PATH.");
    }

    private static string Quote(string arg) => arg.Contains(' ') ? $"\"{arg}\"" : arg;
}
