using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Objectives;

namespace RandomDungeonFighter.CoreGameEngine.DungeonGen.Layout;

/// <summary>
/// The gameplay scenario layer for a single generated dungeon, separate from geometry.
/// Holds theme, difficulty, room roles, the active objective, and completion state.
/// </summary>
public sealed class DungeonScenario
{
    /// <summary>Region id of the celestial body that owns this dungeon.</summary>
    public Guid CelestialBodyRegionId { get; }

    /// <summary>Index of this dungeon within the celestial body (matches <c>DungeonIndex</c> in layout data).</summary>
    public int DungeonIndex { get; }

    /// <summary>Display name (e.g. "Orc Lair 1").</summary>
    public string DungeonName { get; }

    /// <summary>Thematic identity of the dungeon.</summary>
    public DungeonTheme Theme { get; }

    /// <summary>Overall dungeon difficulty (1ù10).</summary>
    public int Difficulty { get; }

    /// <summary>The primary objective for this dungeon.</summary>
    public DungeonObjective Objective { get; }

    /// <summary>Whether this dungeon has been completed.</summary>
    public bool IsCompleted { get; private set; }

    /// <summary>Whether the boss has been spawned for this scenario.</summary>
    public bool BossSpawned { get; set; }

    /// <summary>The boss monster's display name (set when boss spawns).</summary>
    public string? BossName { get; set; }

    /// <summary>The boss monster's strength metric: STR + DEX + INT (set when boss spawns).</summary>
    public double BossStrength { get; set; }

    /// <summary>Room roles keyed by <c>PlacedRoom.Id</c>.</summary>
    public IReadOnlyDictionary<int, RoomType> RoomRoles { get; }

    public DungeonScenario(
        Guid celestialBodyRegionId,
        int dungeonIndex,
        string dungeonName,
        DungeonTheme theme,
        int difficulty,
        DungeonObjective objective,
        IReadOnlyDictionary<int, RoomType> roomRoles)
    {
        CelestialBodyRegionId = celestialBodyRegionId;
        DungeonIndex = dungeonIndex;
        DungeonName = dungeonName;
        Theme = theme;
        Difficulty = difficulty;
        Objective = objective;
        RoomRoles = roomRoles;
    }

    /// <summary>
    /// Marks the dungeon as completed. Can only be set once.
    /// </summary>
    public void MarkCompleted()
    {
        if (!IsCompleted)
            IsCompleted = true;
    }

    /// <summary>Restores completion and boss metadata from a save (idempotent).</summary>
    public void RestoreSavedProgress(bool isCompleted, bool bossSpawned, string? bossName, double bossStrength)
    {
        if (isCompleted && !IsCompleted)
            IsCompleted = true;
        BossSpawned = bossSpawned;
        BossName = bossName;
        BossStrength = bossStrength;
    }
}
