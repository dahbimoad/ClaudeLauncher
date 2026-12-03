using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;

namespace ClaudeLauncher;

/// <summary>
/// The user's DeepSeek API key, kept per Windows user in %APPDATA%\ClaudeLauncher\deepseek-key.txt
/// (never in the app folder or the repo). DeepSeek mode reads it from there at launch.
/// </summary>
public static class DeepSeekKey
{
    public static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ClaudeLauncher", "deepseek-key.txt");

    private static readonly Uri BalanceEndpoint = new("https://api.deepseek.com/user/balance");

    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };

    public static bool IsSaved => File.Exists(FilePath) && File.ReadAllText(FilePath).Trim().Length > 0;

    public static void Save(string key)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, key.Trim());
    }

    /// <summary>
    /// Asks DeepSeek whether the key works. Returns null when it does, otherwise a message for the user.
    /// Network failures are reported the same way so the dialog can show them instead of crashing.
    /// </summary>
    public static async Task<string?> CheckAsync(string key)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, BalanceEndpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key.Trim());
        try
        {
            using var response = await Http.SendAsync(request);
            return response.StatusCode switch
            {
                HttpStatusCode.OK => null,
                HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden =>
                    "DeepSeek rejected this key. Copy it again from platform.deepseek.com/api_keys.",
                _ => $"DeepSeek answered {(int)response.StatusCode} {response.ReasonPhrase}. Try again in a moment.",
            };
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            Log.Error("DeepSeek key check could not reach api.deepseek.com", ex);
            return "Could not reach DeepSeek. Check your internet connection and try again.";
        }
    }
}
