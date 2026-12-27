using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Microsoft.Win32;

namespace ClaudeLauncher;

public partial class MainWindow : Window
{
    private static readonly string ProjectsRoot = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "projects");

    // The launcher often stays open for days, so checking only at startup would miss releases.
    private static readonly TimeSpan UpdateCheckInterval = TimeSpan.FromHours(6);

    private readonly LauncherState _state = LauncherState.Load();
    private readonly AppUpdater _updater = new();
    private readonly DispatcherTimer _updateTimer = new() { Interval = UpdateCheckInterval };
    private List<ProjectEntry> _allProjects = [];

    // Set while the code itself checks a mode button, so OnModeChecked does not treat it as a user choice.
    private bool _showingSavedMode;

    public MainWindow()
    {
        InitializeComponent();
        ShowMode(_state.Mode);
        if (Environment.GetCommandLineArgs().Contains(AppUpdater.StartMinimizedArgument))
            WindowState = WindowState.Minimized;
        _updateTimer.Tick += async (_, _) => await CheckForUpdateAsync();
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        _updateTimer.Start();
        await CheckForUpdateAsync();
    }

    private async Task<UpdateCheck> CheckForUpdateAsync()
    {
        var check = await _updater.DownloadLatestAsync();
        if (check.Outcome == UpdateOutcome.Downloaded)
        {
            UpdateText.Text = $"Version {check.Version} is ready.";
            ShowUpdateBannerIfManual();
            InstallUpdateIfIdle();
        }
        return check;
    }

    // With automatic updates on there is nothing for the user to click, so the banner stays hidden.
    private void ShowUpdateBannerIfManual() =>
        UpdateBanner.Visibility = _updater.IsUpdateReady && !_state.AutoUpdate ? Visibility.Visible : Visibility.Collapsed;

    // An automatic update restarts the app, so it waits until the user is not using it: minimized or behind
    // another window, with no settings or key dialog open. It then comes back minimized, out of the way.
    private void InstallUpdateIfIdle()
    {
        if (!_state.AutoUpdate || !_updater.IsUpdateReady || OwnedWindows.Count > 0) return;
        if (WindowState == WindowState.Minimized || !IsActive)
            _updater.RestartIntoUpdateMinimized();
    }

    private void OnStateChanged(object? sender, EventArgs e) => InstallUpdateIfIdle();

    private void OnDeactivated(object? sender, EventArgs e) => InstallUpdateIfIdle();

    private void OnRestartToUpdateClick(object sender, RoutedEventArgs e) => _updater.RestartIntoUpdate();

    private void OnClosed(object? sender, EventArgs e) => _updater.ApplyAfterExit();

    private void OnSourceInitialized(object? sender, EventArgs e) => DarkTitleBar.Apply(this);

    private void OnSettingsClick(object sender, RoutedEventArgs e)
    {
        new SettingsWindow(_state, _updater, CheckForUpdateAsync) { Owner = this }.ShowDialog();
        ShowUpdateBannerIfManual();
    }

    private ProjectEntry? SelectedProject => ProjectList.SelectedItem as ProjectEntry;

    // Re-reading the folder on every activation picks up projects created while the launcher was open.
    private void OnActivated(object? sender, EventArgs e)
    {
        Reload(SelectedProject?.FolderPath);
        SearchBox.Focus();
        SearchBox.SelectAll();
    }

    private void Reload(string? keepSelectedPath)
    {
        _allProjects = ProjectEntry.LoadAll(ProjectsRoot, _state);
        ApplyFilter(keepSelectedPath);
    }

    private void ApplyFilter(string? keepSelectedPath = null)
    {
        var query = SearchBox.Text.Trim();
        var visible = _allProjects
            .Where(p => p.Name.Contains(query, StringComparison.OrdinalIgnoreCase))
            .ToList();

        ProjectList.ItemsSource = visible;
        ProjectList.SelectedItem = visible.FirstOrDefault(p => p.FolderPath == keepSelectedPath)
                                   ?? visible.FirstOrDefault();
        if (ProjectList.SelectedItem is not null)
            ProjectList.ScrollIntoView(ProjectList.SelectedItem);
    }

    private void OnSearchChanged(object sender, TextChangedEventArgs e)
    {
        SearchHint.Visibility = SearchBox.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        ApplyFilter();
    }

    private void OnSearchKeyDown(object sender, KeyEventArgs e)
    {
        var ctrl = Keyboard.Modifiers.HasFlag(ModifierKeys.Control);
        switch (e.Key)
        {
            case Key.Down: MoveSelection(+1); break;
            case Key.Up: MoveSelection(-1); break;
            case Key.Enter when ctrl: Launch(SelectedProject, TerminalLauncher.OpenInNewWindow); break;
            case Key.Enter: Launch(SelectedProject, TerminalLauncher.OpenInCurrentWindow); break;
            case Key.P when ctrl: TogglePin(SelectedProject); break;
            case Key.D when ctrl: SwitchMode(); break;
            case Key.Escape: SearchBox.Clear(); break;
            default: return;
        }
        e.Handled = true;
    }

    private void MoveSelection(int step)
    {
        var count = ProjectList.Items.Count;
        if (count == 0) return;
        ProjectList.SelectedIndex = Math.Clamp(ProjectList.SelectedIndex + step, 0, count - 1);
        ProjectList.ScrollIntoView(ProjectList.SelectedItem);
    }

    private ProjectEntry? RowProject(object sender) => (sender as FrameworkElement)?.DataContext as ProjectEntry;

    private void OnListDoubleClick(object sender, MouseButtonEventArgs e) =>
        Launch(SelectedProject, TerminalLauncher.OpenInCurrentWindow);

    private void OnOpenClick(object sender, RoutedEventArgs e) =>
        Launch(SelectedProject, TerminalLauncher.OpenInCurrentWindow);

    private void OnNewWindowClick(object sender, RoutedEventArgs e) =>
        Launch(SelectedProject, TerminalLauncher.OpenInNewWindow);

    private void OnPinClick(object sender, RoutedEventArgs e) => TogglePin(RowProject(sender));

    private void OnMenuOpenClick(object sender, RoutedEventArgs e) =>
        Launch(RowProject(sender), TerminalLauncher.OpenInCurrentWindow);

    private void OnMenuNewWindowClick(object sender, RoutedEventArgs e) =>
        Launch(RowProject(sender), TerminalLauncher.OpenInNewWindow);

    private void OnMenuPinClick(object sender, RoutedEventArgs e) => TogglePin(RowProject(sender));

    private void OnMenuExplorerClick(object sender, RoutedEventArgs e)
    {
        if (RowProject(sender) is not { } project) return;
        var explorer = new ProcessStartInfo("explorer.exe") { UseShellExecute = false };
        explorer.ArgumentList.Add(project.FolderPath);
        Process.Start(explorer);
    }

    private void OnRemoveClick(object sender, RoutedEventArgs e)
    {
        if (RowProject(sender) is not { } project) return;
        if (MessageBox.Show(this,
                $"Remove this folder from the list?\n\n{project.FolderPath}\n\nYour files will stay on disk. You can restore the entry with Add folder.",
                "Remove folder", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No)
            != MessageBoxResult.Yes) return;

        _state.RemoveFolder(project.FolderPath);
        _state.Save();
        Reload(null);
    }

    private void OnAddFolderClick(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "Add folders to Claude Launcher", Multiselect = true };
        if (dialog.ShowDialog(this) != true) return;

        foreach (var folder in dialog.FolderNames)
            _state.AddFolder(folder);
        _state.Save();

        SearchBox.Clear();
        Reload(dialog.FolderNames[0]);
    }

    private void TogglePin(ProjectEntry? project)
    {
        if (project is null) return;
        _state.TogglePin(project.FolderPath);
        _state.Save();
        Reload(project.FolderPath);
    }

    private void OnModeChecked(object sender, RoutedEventArgs e)
    {
        if (_showingSavedMode) return;

        var chosen = (LaunchMode)((FrameworkElement)sender).Tag;
        if (!HasKeyOrAsks(chosen))
        {
            ShowMode(_state.Mode);
            return;
        }
        _state.Mode = chosen;
        _state.Save();
        ShowMode(chosen);
    }

    // Ctrl+D steps through the modes in the order they appear on screen.
    private void SwitchMode() => ModeButton(_state.Mode switch
    {
        LaunchMode.Claude => LaunchMode.DeepSeek,
        LaunchMode.DeepSeek => LaunchMode.Qwen,
        LaunchMode.Qwen => LaunchMode.Codex,
        LaunchMode.Codex => LaunchMode.Claude,
        _ => throw new ArgumentOutOfRangeException(nameof(_state.Mode), _state.Mode, null),
    }).IsChecked = true;

    private RadioButton ModeButton(LaunchMode mode) => mode switch
    {
        LaunchMode.Claude => ClaudeModeButton,
        LaunchMode.DeepSeek => DeepSeekModeButton,
        LaunchMode.Qwen => QwenModeButton,
        LaunchMode.Codex => CodexModeButton,
        _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, null),
    };

    // Modes that bill an API key of their own; Claude and Codex use the CLI's own login.
    private static ApiKey? KeyFor(LaunchMode mode) => mode switch
    {
        LaunchMode.DeepSeek => ApiKey.DeepSeek,
        LaunchMode.Qwen => ApiKey.OpenUncensored,
        _ => null,
    };

    private bool HasKeyOrAsks(LaunchMode mode) =>
        KeyFor(mode) is not { } key || key.IsSaved || AskForKey(key);

    private void OnChangeDeepSeekKeyClick(object sender, RoutedEventArgs e) => AskForKey(ApiKey.DeepSeek);

    private void OnChangeQwenKeyClick(object sender, RoutedEventArgs e) => AskForKey(ApiKey.OpenUncensored);

    private bool AskForKey(ApiKey key) => new ApiKeyWindow(key) { Owner = this }.ShowDialog() == true;

    private void ShowMode(LaunchMode mode)
    {
        _showingSavedMode = true;
        ModeButton(mode).IsChecked = true;
        _showingSavedMode = false;

        (OpenButton.Content, ModeHint.Text) = mode switch
        {
            LaunchMode.Claude => ("Open Claude", "Uses your Claude plan"),
            LaunchMode.DeepSeek => ("Open on DeepSeek", "Billed to your DeepSeek key"),
            LaunchMode.Qwen => ("Open on Qwen", "Billed to OpenUncensored"),
            LaunchMode.Codex => ("Open Codex", "Uses your ChatGPT / OpenAI login"),
            _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, null),
        };
    }

    private void Launch(ProjectEntry? project, Action<ProjectEntry, LaunchMode> openTerminal)
    {
        if (project is null) return;
        // The key file can disappear between sessions (another PC, cleaned AppData): ask again rather than open a dead tab.
        if (!HasKeyOrAsks(_state.Mode)) return;

        try
        {
            openTerminal(project, _state.Mode);
        }
        catch (Exception ex) when (ex is Win32Exception or FileNotFoundException)
        {
            // Stays open so the user can retry; the log names the missing program.
            Log.Error($"Could not open a terminal for '{project.Name}' ({project.FolderPath})", ex);
            return;
        }
        _state.RecordLaunch(project.FolderPath);
        _state.Save();

        SearchBox.Clear();
        // Re-sort now so the new count shows straight away, not only on the next activation.
        Reload(project.FolderPath);
        WindowState = WindowState.Minimized;
    }
}
