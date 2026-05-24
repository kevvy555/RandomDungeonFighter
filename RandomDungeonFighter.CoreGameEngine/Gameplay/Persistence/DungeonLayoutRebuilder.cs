using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.Regions;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;

/// <summary>
/// Reconstructs minimal <see cref="SphereDungeonLayout"/> metadata for legacy saves
/// that persisted floor entities but not layout.
/// </summary>
public static class DungeonLayoutRebuilder
{
    private const double DefaultCrossSectionRadiusTiles = 32.0;

    /// <summary>
    /// Builds a layout with enough <see cref="SphereDungeonLayout.LevelInfo"/> entries
    /// for depth filtering and rendering after load.
    /// </summary>
    public static SphereDungeonLayout BuildMinimal(CelestialBodyState state)
    {
        var layout = new SphereDungeonLayout();
        var depthLevels = new HashSet<int>();
        var dungeonByDepth = new Dictionary<int, int>();

        foreach (var monster in EnumerateMonsters(state))
        {
            depthLevels.Add(monster.DepthLevel);
            dungeonByDepth[monster.DepthLevel] = monster.DungeonIndex;
        }

        foreach (var placed in state.PlacedObjects)
        {
            depthLevels.Add(placed.DepthLevel);
            dungeonByDepth[placed.DepthLevel] = placed.DungeonIndex;
        }

        var chunkAbsZs = state.ResourceChunks
            .Where(c => c.IsActive)
            .Select(c => (long)Math.Round(c.Z))
            .Distinct()
            .OrderBy(z => z)
            .ToList();

        if (depthLevels.Count == 0 && chunkAbsZs.Count > 0)
        {
            for (var i = 0; i < chunkAbsZs.Count; i++)
            {
                layout.Levels.Add(new SphereDungeonLayout.LevelInfo(
                    i,
                    chunkAbsZs[i],
                    chunkAbsZs[i],
                    DefaultCrossSectionRadiusTiles,
                    0));
            }
        }
        else
        {
            var defaultAbsZ = chunkAbsZs.Count > 0 ? chunkAbsZs[0] : 0L;
            foreach (var depth in depthLevels.OrderBy(d => d))
            {
                var absZ = chunkAbsZs.Count > depth && depth >= 0
                    ? chunkAbsZs[Math.Min(depth, chunkAbsZs.Count - 1)]
                    : defaultAbsZ;
                var dungeonIndex = dungeonByDepth.TryGetValue(depth, out var di) ? di : 0;
                layout.Levels.Add(new SphereDungeonLayout.LevelInfo(
                    depth,
                    absZ,
                    absZ,
                    DefaultCrossSectionRadiusTiles,
                    dungeonIndex));
            }
        }

        if (layout.Levels.Count == 0)
            return layout;

        foreach (var di in layout.Levels.Select(l => l.DungeonIndex).Distinct().OrderBy(i => i))
        {
            var levelCount = layout.Levels.Count(l => l.DungeonIndex == di);
            layout.Dungeons.Add(new SphereDungeonLayout.DungeonInfo(di, levelCount, 0));
        }

        return layout;
    }

    public static bool NeedsMinimalLayoutRebuild(CelestialBodyState state) =>
        state.DungeonLayout is null
        && (state.ResourceChunks.Count > 0
            || state.DeadMonsters.Count > 0
            || state.Monsters.Count > 0
            || state.PlacedObjects.Count > 0);

    private static IEnumerable<MonsterInstance> EnumerateMonsters(CelestialBodyState state)
    {
        foreach (var m in state.DeadMonsters)
            yield return m;
        foreach (var m in state.Monsters)
            yield return m;
    }
}
