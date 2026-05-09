namespace RandomDungeonFighter.CoreGameEngine.DungeonGen.Layout;

/// <summary>
/// The thematic identity of a dungeon. Determines monster types,
/// objective flavour, and future art/sound direction.
/// </summary>
public enum DungeonTheme
{
    /// <summary>An orc-infested underground lair.</summary>
    OrcLair
}

/// <summary>
/// Extension helpers for <see cref="DungeonTheme"/>.
/// </summary>
public static class DungeonThemeExtensions
{
    /// <summary>
    /// Returns a player-facing display name for the theme (e.g. "Orc Lair").
    /// </summary>
    public static string ToDisplayName(this DungeonTheme theme) => theme switch
    {
        DungeonTheme.OrcLair => "Orc Lair",
        _ => theme.ToString()
    };
}
