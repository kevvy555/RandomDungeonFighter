using System;

namespace RandomDungeonFighter.CoreGameEngine.DungeonGen.Layout;

/// <summary>
/// A record of a dungeon that has been completed by a character.
/// Stored on the character and persisted via the save system.
/// </summary>
public sealed class DungeonCompletionRecord
{
    /// <summary>Display name of the completed dungeon (e.g. "Orc Lair 1").</summary>
    public string DungeonName { get; init; } = "";

    /// <summary>UTC timestamp when the dungeon was completed.</summary>
    public DateTime CompletedAtUtc { get; init; }

    /// <summary>Difficulty level of the completed dungeon (1–10).</summary>
    public int Difficulty { get; init; }

    /// <summary>Display name of the boss that was defeated.</summary>
    public string BossName { get; init; } = "";

    /// <summary>Strength metric of the boss (sum of STR + DEX + INT).</summary>
    public double BossStrength { get; init; }
}
