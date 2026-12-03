using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace ClaudeLauncher;

/// <summary>Asks for the DeepSeek API key, checks it with DeepSeek, and saves it. DialogResult is true once saved.</summary>
public partial class DeepSeekKeyWindow : Window
{
    public DeepSeekKeyWindow()
    {
        InitializeComponent();
    }

    private void OnLoaded(object sender, RoutedEventArgs e) => KeyBox.Focus();

    // Same dark title bar as the main window.
    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        const int DwmwaUseImmersiveDarkMode = 20;
        var enabled = 1;
        DwmSetWindowAttribute(new WindowInteropHelper(this).Handle, DwmwaUseImmersiveDarkMode, ref enabled, sizeof(int));
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    private void OnKeyChanged(object sender, RoutedEventArgs e)
    {
        SaveButton.IsEnabled = KeyBox.Password.Trim().Length > 0;
        StatusText.Visibility = Visibility.Collapsed;
    }

    private async void OnSaveClick(object sender, RoutedEventArgs e)
    {
        SaveButton.IsEnabled = false;
        ShowStatus("Checking with DeepSeek…", (Brush)FindResource("Muted"));

        var problem = await DeepSeekKey.CheckAsync(KeyBox.Password);
        // Cancel or Esc during the check already closed the dialog; the user no longer wants this key saved.
        if (!IsVisible) return;
        if (problem is not null)
        {
            ShowStatus(problem, Brushes.IndianRed);
            SaveButton.IsEnabled = true;
            return;
        }

        DeepSeekKey.Save(KeyBox.Password);
        Log.Info($"DeepSeek key checked and saved to {DeepSeekKey.FilePath}");
        DialogResult = true;
    }

    private void ShowStatus(string message, Brush color)
    {
        StatusText.Text = message;
        StatusText.Foreground = color;
        StatusText.Visibility = Visibility.Visible;
    }
}
