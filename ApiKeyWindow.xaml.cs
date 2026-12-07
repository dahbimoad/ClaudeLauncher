using System.Windows;
using System.Windows.Media;

namespace ClaudeLauncher;

/// <summary>Asks for a mode's API key, checks it with the provider, and saves it. DialogResult is true once saved.</summary>
public partial class ApiKeyWindow : Window
{
    private readonly ApiKey _key;

    public ApiKeyWindow(ApiKey key)
    {
        _key = key;
        InitializeComponent();

        Title = $"{key.Provider} API key";
        HeadingText.Text = $"Paste your {key.Provider} API key";
        ExplanationText.Text =
            $"{key.ModeLabel} mode bills your {key.Provider} account, not your Claude plan. Get a key at " +
            $"{key.WhereToGetIt}. It is checked with {key.Provider}, then saved only on this PC.";
    }

    private void OnLoaded(object sender, RoutedEventArgs e) => KeyBox.Focus();

    private void OnSourceInitialized(object? sender, EventArgs e) => DarkTitleBar.Apply(this);

    private void OnKeyChanged(object sender, RoutedEventArgs e)
    {
        SaveButton.IsEnabled = KeyBox.Password.Trim().Length > 0;
        StatusText.Visibility = Visibility.Collapsed;
    }

    private async void OnSaveClick(object sender, RoutedEventArgs e)
    {
        SaveButton.IsEnabled = false;
        ShowStatus($"Checking with {_key.Provider}…", (Brush)FindResource("Muted"));

        var problem = await _key.CheckAsync(KeyBox.Password);
        // Cancel or Esc during the check already closed the dialog; the user no longer wants this key saved.
        if (!IsVisible) return;
        if (problem is not null)
        {
            ShowStatus(problem, Brushes.IndianRed);
            SaveButton.IsEnabled = true;
            return;
        }

        _key.Save(KeyBox.Password);
        Log.Info($"{_key.Provider} key checked and saved to {_key.FilePath}");
        DialogResult = true;
    }

    private void ShowStatus(string message, Brush color)
    {
        StatusText.Text = message;
        StatusText.Foreground = color;
        StatusText.Visibility = Visibility.Visible;
    }
}
