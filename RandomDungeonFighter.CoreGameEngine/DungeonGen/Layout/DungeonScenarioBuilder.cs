using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Objectives;

namespace RandomDungeonFighter.CoreGameEngine.DungeonGen.Layout;

/// <summary>
/// Builds <see cref="DungeonScenario"/> instances from a generated <see cref="SphereDungeonLayout"/>.
/// Called after geometry generation to create the scenario layer that drives objectives,
/// room roles, boss spawning, and completion tracking.
/// </summary>
public static class DungeonScenarioBuilder
{
    /// <summary>
    /// Creates one <see cref="DungeonScenario"/> per dungeon in the layout.
    /// Returns a dictionary keyed by <c>DungeonIndex</c>.
    /// </summary>
    public static Dictionary<DungeonScenarioKey, DungeonScenario> BuildScenarios(
        Guid celestialBodyRegionId,
        SphereDungeonLayout layout,
        int seed)
    {
        var rng = new Random(seed);
        var result = new Dictionary<DungeonScenarioKey, DungeonScenario>();

        // Get distinct dungeon indices from the layout
        var dungeonIndices = layout.Dungeons
            .Select(d => d.Index)
            .Distinct()
            .OrderBy(i => i)
            .ToList();

        foreach (var dungeonIndex in dungeonIndices)
        {
            // 1. Assign room roles (one Boss, rest Normal)
            var roomRoles = RoomRoleAssigner.AssignRoles(
                layout.Rooms, layout.Levels, dungeonIndex, rng);

            // 2. Find the boss room Id
            int bossRoomId = -1;
            foreach (var kvp in roomRoles)
            {
                if (kvp.Value == RoomType.Boss)
                {
                    bossRoomId = kvp.Key;
                    break;
                }
            }

            // 3. Compute difficulty: clamp(levelCount / 2 + random(-1, 2), 1, 10)
            var dungeonInfo = layout.Dungeons.FirstOrDefault(d => d.Index == dungeonIndex);
            var levelCount = dungeonInfo.LevelCount;
            var difficulty = Math.Clamp(levelCount / 2 + rng.Next(-1, 3), 1, 10);

            // 4. Create the dungeon name
            var dungeonName = $"Orc Lair {dungeonIndex + 1}";

            // 5. Create the objective (display text updated with boss name when boss spawns)
            var displayText = $"Kill the boss in {dungeonName}";
            var objective = new DungeonObjective(ObjectiveType.KillBoss, bossRoomId, displayText);

            // 6. Build the scenario
            var scenario = new DungeonScenario(
                celestialBodyRegionId,
                dungeonIndex,
                dungeonName,
                DungeonTheme.OrcLair,
                difficulty,
                objective,
                roomRoles);

            result[new DungeonScenarioKey(celestialBodyRegionId, dungeonIndex)] = scenario;
        }

        return result;
    }
}
