using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Doors;

// ──────────────────────────────────────────────────────────────
//  Per-level door configuration (rolled once during generation)
// ──────────────────────────────────────────────────────────────

/// <summary>
/// Per dungeon-level configuration that determines hinge placement and swing
/// direction for all single doors on that level. Rolled once during generation.
/// </summary>
public sealed class DoorLevelConfig
{
    /// <summary>Dungeon level index this config applies to.</summary>
    public int LevelIndex { get; init; }

    /// <summary>Dungeon index within the celestial body.</summary>
    public int DungeonIndex { get; init; }

    /// <summary>Which side of the doorway all single doors hinge on.</summary>
    public DoorHingeSide HingeSide { get; init; }

    /// <summary>Default swing direction for all single doors on this level.</summary>
    public DoorSwingDirection SwingDirection { get; init; }

    /// <summary>
    /// When true, all doors on this level swing both ways (push from either side).
    /// When false, doors are directional and only swing in <see cref="SwingDirection"/>.
    /// </summary>
    public bool IsTwoWaySwing { get; init; }

    /// <summary>
    /// Creates a random <see cref="DoorLevelConfig"/> for the given level.
    /// </summary>
    public static DoorLevelConfig Roll(int dungeonIndex, int levelIndex, Random rng, DoorSwingMode swingMode = DoorSwingMode.Random)
    {
        var isTwoWay = swingMode switch
        {
            DoorSwingMode.BothWays => true,
            DoorSwingMode.OneWay => false,
            _ => rng.Next(2) == 0, // Random
        };

        return new DoorLevelConfig
        {
            LevelIndex = levelIndex,
            DungeonIndex = dungeonIndex,
            HingeSide = rng.Next(2) == 0 ? DoorHingeSide.RoomSide : DoorHingeSide.CorridorSide,
            SwingDirection = rng.Next(2) == 0 ? DoorSwingDirection.Left : DoorSwingDirection.Right,
            IsTwoWaySwing = isTwoWay,
        };
    }
}

// ──────────────────────────────────────────────────────────────
//  Door material configuration (depth-weighted random selection)
// ──────────────────────────────────────────────────────────────

/// <summary>
/// A single entry in the door material table. The entry is eligible for selection
/// when the dungeon depth (level index) falls within [<see cref="MinDepth"/>, <see cref="MaxDepth"/>].
/// </summary>
public sealed record DoorMaterialEntry(
    DefinitionId MaterialId,
    int MinDepth,
    int MaxDepth,
    int Weight,
    double BaseDurability,
    double SurfaceHardness);

/// <summary>
/// Configurable table that maps dungeon depth to a weighted set of door materials.
/// Used during generation to randomly select a material for each door.
/// </summary>
public sealed class DoorMaterialConfig
{
    /// <summary>All material entries. Entries are filtered by depth at selection time.</summary>
    public List<DoorMaterialEntry> Entries { get; } = [];

    /// <summary>
    /// Selects a random door material appropriate for the given dungeon depth.
    /// Returns null if no entries match the depth.
    /// </summary>
    public DoorMaterialEntry? SelectMaterial(int depth, Random rng)
    {
        // Build weighted pool of eligible entries
        var totalWeight = 0;
        Span<int> cumulativeWeights = stackalloc int[Entries.Count];
        var eligibleCount = 0;

        for (var i = 0; i < Entries.Count; i++)
        {
            var entry = Entries[i];
            if (depth >= entry.MinDepth && depth <= entry.MaxDepth)
            {
                totalWeight += entry.Weight;
                cumulativeWeights[eligibleCount] = totalWeight;
                eligibleCount++;
            }
        }

        if (eligibleCount == 0 || totalWeight <= 0)
            return null;

        var roll = rng.Next(totalWeight);
        var eligibleIdx = 0;
        for (var i = 0; i < Entries.Count; i++)
        {
            var entry = Entries[i];
            if (depth < entry.MinDepth || depth > entry.MaxDepth)
                continue;

            if (roll < cumulativeWeights[eligibleIdx])
                return entry;

            eligibleIdx++;
        }

        // Fallback (should not happen with correct weights)
        return Entries[0];
    }

    /// <summary>
    /// Creates a default door material configuration suitable for most dungeons.
    /// Wood is common at all depths, iron appears at mid-depths, stone at deep levels.
    /// </summary>
    public static DoorMaterialConfig CreateDefault()
    {
        var config = new DoorMaterialConfig();
        config.Entries.Add(new DoorMaterialEntry(
            new DefinitionId("mat_wood"), MinDepth: 0, MaxDepth: int.MaxValue,
            Weight: 60, BaseDurability: 100.0, SurfaceHardness: 20.0));
        config.Entries.Add(new DoorMaterialEntry(
            new DefinitionId("mat_iron"), MinDepth: 3, MaxDepth: int.MaxValue,
            Weight: 30, BaseDurability: 250.0, SurfaceHardness: 55.0));
        config.Entries.Add(new DoorMaterialEntry(
            new DefinitionId("mat_stone"), MinDepth: 6, MaxDepth: int.MaxValue,
            Weight: 10, BaseDurability: 400.0, SurfaceHardness: 70.0));
        return config;
    }
}
