using System.Text.Json.Serialization;

namespace ClaudeLauncher;

/// <summary>Which backend a launched Claude Code session talks to.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<LaunchMode>))]
public enum LaunchMode
{
    /// <summary>Plain <c>claude</c>: the user's own Anthropic login or plan.</summary>
    Claude,

    /// <summary>Claude Code pointed at DeepSeek's API and billed to the user's DeepSeek key.</summary>
    DeepSeek,
}
