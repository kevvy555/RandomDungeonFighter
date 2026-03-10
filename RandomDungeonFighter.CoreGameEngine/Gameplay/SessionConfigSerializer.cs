using System.Text.Json;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

/// <summary>
/// Serializes/deserializes <see cref="SessionConfig"/> to/from JSON so it can be
/// passed between processes (e.g. MonoGame → Stride via a temp file).
/// </summary>
public static class SessionConfigSerializer
{
    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = false,
        PropertyNamingPolicy = null  // keep PascalCase to match constructor parameter names
    };

    private static readonly JsonSerializerOptions ReadOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static string ToJson(SessionConfig config) =>
        JsonSerializer.Serialize(config, WriteOptions);

    public static SessionConfig? FromJson(string json) =>
        JsonSerializer.Deserialize<SessionConfig>(json, ReadOptions);
}
