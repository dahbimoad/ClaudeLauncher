using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;

namespace ClaudeLauncher;

/// <summary>
/// An API key a launch mode bills, kept per Windows user in %APPDATA%\ClaudeLauncher\&lt;file&gt;
/// (never in the app folder or the repo). The mode's script reads it from there at launch.
/// </summary>
public sealed class ApiKey
{
    public static readonly ApiKey DeepSeek = new(
        provider: "DeepSeek",
        fileName: "deepseek-key.txt",
        checkEndpoint: new Uri("https://api.deepseek.com/user/balance"),
        whereToGetIt: "platform.deepseek.com/api_keys",
        modeLabel: "DeepSeek");

    public static readonly ApiKey OpenUncensored = new(
        provider: "OpenUncensored",
        fileName: "openuncensored-key.txt",
        checkEndpoint: new Uri("https://api.openuncensored.com/v1/credits"),
        whereToGetIt: "openuncensored.com/credits",
        modeLabel: "Qwen");

    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };

    private readonly Uri _checkEndpoint;

    private ApiKey(string provider, string fileName, Uri checkEndpoint, string whereToGetIt, string modeLabel)
    {
        Provider = provider;
        FilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ClaudeLauncher", fileName);
        _checkEndpoint = checkEndpoint;
        WhereToGetIt = whereToGetIt;
        ModeLabel = modeLabel;
    }

    /// <summary>The company that bills the key, as shown to the user.</summary>
    public string Provider { get; }

    public string FilePath { get; }

    /// <summary>The page where the user creates or buys the key.</summary>
    public string WhereToGetIt { get; }

    /// <summary>The "Run with" button that uses this key.</summary>
    public string ModeLabel { get; }

    public bool IsSaved => File.Exists(FilePath) && File.ReadAllText(FilePath).Trim().Length > 0;

    public void Save(string key)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, key.Trim());
    }

    /// <summary>
    /// Asks the provider whether the key works. Returns null when it does, otherwise a message for the user.
    /// Network failures are reported the same way so the dialog can show them instead of crashing.
    /// </summary>
    public async Task<string?> CheckAsync(string key)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, _checkEndpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key.Trim());
        try
        {
            using var response = await Http.SendAsync(request);
            return response.StatusCode switch
            {
                HttpStatusCode.OK => null,
                HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden =>
                    $"{Provider} rejected this key. Copy it again from {WhereToGetIt}.",
                _ => $"{Provider} answered {(int)response.StatusCode} {response.ReasonPhrase}. Try again in a moment.",
            };
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            Log.Error($"{Provider} key check could not reach {_checkEndpoint.Host}", ex);
            return $"Could not reach {Provider}. Check your internet connection and try again.";
        }
    }
}
