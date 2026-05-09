using System.Text.Json;

using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
namespace RandomDungeonFighter.CoreGameEngine.Gameplay.Session;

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
