using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Services;

namespace RandomDungeonFighter.CoreGameEngine.Monsters;

/// <summary>
/// Spawns monsters in dungeon rooms based on species configs, depth level, and population caps.
/// Uses a seeded RNG so the same dungeon produces deterministic spawns on first generation.
/// </summary>
public sealed class MonsterSpawner
{
    private readonly IReadOnlyList<MonsterConfig> _species;
    private readonly IDefinitionStore _defs;
    private readonly MonsterWeaponGenerator? _weaponGen;
    private readonly Random _rng;

    public MonsterSpawner(IReadOnlyList<MonsterConfig> species, IDefinitionStore defs, int seed,
        ItemStorageService? itemStorage = null)
    {
        _species = species;
        _defs = defs;
        _rng = new Random(seed);
        _weaponGen = itemStorage is not null ? new MonsterWeaponGenerator(defs, itemStorage, seed) : null;
    }

    /// <summary>
    /// Attempts to spawn monsters for a given dungeon level. Evaluates each room on the level
    /// and rolls against each species' spawn chance, respecting the per-level population cap.
    /// Returns newly spawned monsters (caller adds them to the active monster list).
    /// </summary>
    /// <param name="rooms">Rooms on this dungeon level.</param>
    /// <param name="depthLevel">Current dungeon depth level index (0 = first level).</param>
    /// <param name="existingMonsters">Already-alive monsters on this level, used for cap checking.</param>
    public List<MonsterInstance> SpawnForLevel(
        IReadOnlyList<SphereDungeonLayout.RoomInfo> rooms,
        int depthLevel,
        IReadOnlyList<MonsterInstance> existingMonsters)
    {
        var spawned = new List<MonsterInstance>();

        // Count existing monsters per species on this level
        var speciesCounts = new Dictionary<string, int>();
        foreach (var m in existingMonsters)
        {
            if (m.State != MonsterState.Alive || m.DepthLevel != depthLevel)
                continue;

            if (!speciesCounts.TryGetValue(m.SpeciesId, out var count))
                count = 0;
            speciesCounts[m.SpeciesId] = count + 1;
        }

        foreach (var room in rooms)
        {
            if (room.LevelIndex != depthLevel)
                continue;

            foreach (var config in _species)
            {
                // Depth gate
                if (depthLevel < config.MinDepthLevel)
                    continue;

                // Population cap
                speciesCounts.TryGetValue(config.SpeciesId, out var currentCount);
                if (currentCount >= config.MaxPerLevel)
                    continue;

                // Spawn roll
                if (_rng.NextDouble() > config.SpawnChance)
                    continue;

                // Spawn at room center with a small random offset
                var offsetX = (float)(_rng.NextDouble() - 0.5) * Math.Max(1, room.RadiusTiles - 1);
                var offsetY = (float)(_rng.NextDouble() - 0.5) * Math.Max(1, room.RadiusTiles - 1);

                var monster = new MonsterInstance
                {
                    SpeciesId = config.SpeciesId,
                    Config = config,
                    X = room.CenterAbsX + offsetX,
                    Y = room.CenterAbsY + offsetY,
                    DepthLevel = depthLevel,
                    FacingAngle = (float)(_rng.NextDouble() * Math.PI * 2),
                    // Character base fields
                    Kind = CharacterKind.Monster,
                    Name = config.DisplayName,
                    Health = (float)config.BaseHealth,
                    MaxHealth = (float)config.BaseHealth,
                    BaseDamage = (float)config.BaseDamage,
                    VisionRange = config.VisionRange,
                    VisionArcDegrees = config.VisionArcDegrees,
                    BodyMaterialId = new DefinitionId(config.BodyMaterialId),
                    HealthRegenPerSecond = config.HealthRegenPerSecond,
                    // Monster-specific fields
                    State = MonsterState.Alive,
                    Behavior = AiBehavior.Idle,
                    Tier = SimulationTier.Dormant
                };

                monster.ResolveSurfaceHardness(_defs);
                _weaponGen?.GenerateAndEquip(monster);

                spawned.Add(monster);
                speciesCounts[config.SpeciesId] = currentCount + 1;
            }
        }

        return spawned;
    }
}
