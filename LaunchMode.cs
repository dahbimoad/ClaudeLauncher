using System.Text.Json.Serialization;

namespace ClaudeLauncher;

/// <summary>Which coding agent a new tab runs, and which account it bills.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<LaunchMode>))]
public enum LaunchMode
{
    /// <summary>Plain <c>claude</c>: the user's own Anthropic login or plan.</summary>
    Claude,

    /// <summary>Claude Code pointed at DeepSeek's API and billed to the user's DeepSeek key.</summary>
    DeepSeek,

    /// <summary>OpenAI's Codex CLI (<c>codex</c>) with the user's own ChatGPT or OpenAI login.</summary>
    Codex,
}
