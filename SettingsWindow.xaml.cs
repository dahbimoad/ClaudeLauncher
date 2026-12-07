using System.Windows;

namespace ClaudeLauncher;

/// <summary>App settings: automatic updates (with a manual check) and the API keys of the DeepSeek and Qwen modes.</summary>
public partial class SettingsWindow : Window
{
    private readonly LauncherState _state;
    private readonly AppUpdater _updater;
    private readonly Func<Task<UpdateCheck>> _checkForUpdate;

    /// <param name="checkForUpdate">The main window's check, so a found update follows the same install rules.</param>
    public SettingsWindow(LauncherState state, AppUpdater updater, Func<Task<UpdateCheck>> checkForUpdate)
    {
        _state = state;
        _updater = updater;
        _checkForUpdate = checkForUpdate;
        InitializeComponent();

        AutoUpdateToggle.IsChecked = state.AutoUpdate;
        VersionText.Text = $"Claude Launcher {updater.CurrentVersion}";
        UpdateStatusText.Text = updater.IsUpdateReady ? ReadyMessage() : "Checks when the launcher opens and every 6 hours.";
        ShowKeyStatus();
    }

    private void OnSourceInitialized(object? sender, EventArgs e) => DarkTitleBar.Apply(this);

    private void OnAutoUpdateChanged(object sender, RoutedEventArgs e)
    {
        _state.AutoUpdate = AutoUpdateToggle.IsChecked == true;
        _state.Save();
        // The "ready" message names how it will install, which depends on this toggle.
        if (_updater.IsUpdateReady)
            UpdateStatusText.Text = ReadyMessage();
    }

    private async void OnCheckNowClick(object sender, RoutedEventArgs e)
    {
        CheckNowButton.IsEnabled = false;
        UpdateStatusText.Text = "Checking GitHub…";

        var check = await _checkForUpdate();
        UpdateStatusText.Text = check.Outcome switch
        {
            UpdateOutcome.UpToDate => "You have the latest version.",
            UpdateOutcome.Offline => "Could not reach GitHub. Check your internet connection.",
            UpdateOutcome.NotInstalled => "This is a development build, which does not update itself.",
            UpdateOutcome.Downloaded => ReadyMessage(check.Version),
            _ => throw new ArgumentOutOfRangeException(nameof(check), check.Outcome, null),
        };
        CheckNowButton.IsEnabled = true;
    }

    private string ReadyMessage(string? version = null)
    {
        var name = version is null ? "A new version" : $"Version {version}";
        return _state.AutoUpdate
            ? $"{name} is downloaded. It installs as soon as you leave the launcher."
            : $"{name} is downloaded. Click Restart now on the main window, or it installs when you close the app.";
    }

    private void OnChangeDeepSeekKeyClick(object sender, RoutedEventArgs e) => ChangeKey(ApiKey.DeepSeek);

    private void OnChangeQwenKeyClick(object sender, RoutedEventArgs e) => ChangeKey(ApiKey.OpenUncensored);

    private void ChangeKey(ApiKey key)
    {
        new ApiKeyWindow(key) { Owner = this }.ShowDialog();
        ShowKeyStatus();
    }

    private void ShowKeyStatus()
    {
        DeepSeekKeyStatusText.Text = KeyStatus(ApiKey.DeepSeek);
        QwenKeyStatusText.Text = KeyStatus(ApiKey.OpenUncensored);
    }

    private static string KeyStatus(ApiKey key) => key.IsSaved
        ? $"Saved on this PC. {key.ModeLabel} mode bills this key."
        : $"Not set. You will be asked for it the first time you pick {key.ModeLabel}.";
}
