using System.Net.Http;
using Velopack;
using Velopack.Sources;

namespace ClaudeLauncher;

public enum UpdateOutcome
{
    /// <summary>Running from a dev build (dotnet run), which Velopack cannot update.</summary>
    NotInstalled,
    UpToDate,
    /// <summary>GitHub could not be reached; the next check tries again.</summary>
    Offline,
    /// <summary>A newer version is downloaded and ready to install.</summary>
    Downloaded,
}

/// <param name="Version">The downloaded version; set only when <see cref="Outcome"/> is Downloaded.</param>
public sealed record UpdateCheck(UpdateOutcome Outcome, string? Version = null);

/// <summary>Pulls new versions from the GitHub releases of this repo and applies them on restart or exit.</summary>
public sealed class AppUpdater
{
    /// <summary>Passed to the restarted app after an automatic update, so it comes back minimized and out of the way.</summary>
    public const string StartMinimizedArgument = "--minimized";

    private const string RepoUrl = "https://github.com/dahbimoad/ClaudeLauncher";

    private readonly UpdateManager _manager = new(new GithubSource(RepoUrl, null, false));
    private VelopackAsset? _downloaded;

    public string CurrentVersion => _manager.IsInstalled ? _manager.CurrentVersion?.ToString() ?? "unknown" : "development build";

    public bool IsUpdateReady => _downloaded is not null;

    /// <summary>Checks GitHub and downloads the newest release in the background.</summary>
    public async Task<UpdateCheck> DownloadLatestAsync()
    {
        if (!_manager.IsInstalled)
            return new UpdateCheck(UpdateOutcome.NotInstalled);

        try
        {
            var update = await _manager.CheckForUpdatesAsync();
            if (update is null)
                return new UpdateCheck(UpdateOutcome.UpToDate);

            if (_downloaded?.Version != update.TargetFullRelease.Version)
                await _manager.DownloadUpdatesAsync(update);
            _downloaded = update.TargetFullRelease;
            return new UpdateCheck(UpdateOutcome.Downloaded, _downloaded.Version.ToString());
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            // No network or GitHub unreachable: the launcher works fine without updating.
            Log.Error("Update check could not reach GitHub", ex);
            return new UpdateCheck(UpdateOutcome.Offline);
        }
    }

    public void RestartIntoUpdate() => Restart([]);

    public void RestartIntoUpdateMinimized() => Restart([StartMinimizedArgument]);

    private void Restart(string[] restartArguments)
    {
        if (_downloaded is null) return;
        Log.Info($"Installing update {_downloaded.Version} and restarting");
        _manager.ApplyUpdatesAndRestart(_downloaded, restartArguments);
    }

    /// <summary>Installs a downloaded update silently once the app has closed, so the next launch is current.</summary>
    public void ApplyAfterExit()
    {
        if (_downloaded is not null)
            _manager.WaitExitThenApplyUpdates(_downloaded, silent: true, restart: false);
    }
}
