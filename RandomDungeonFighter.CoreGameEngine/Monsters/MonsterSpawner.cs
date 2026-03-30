using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Services;

namespace RandomDungeonFighter.CoreGameEngine.Monsters;

/// <summary>
/// Spawns monsters in dungeon rooms and corridors using a budget system (spec 2.6–2.8).
/// Allocates random counts per room (0–10) and corridor (0–3), then fills them within budget.
/// Uses a seeded RNG so the same dungeon produces deterministic spawns on first generation.
/// </summary>
public sealed class MonsterSpawner
{
    private readonly int _maxMonstersPerRoom;
    private readonly int _maxMonstersPerCorridor;
    private readonly int _baseBudget;
    private readonly int _maxPerLevelOverride;

    private readonly IReadOnlyList<MonsterConfig> _species;
    private readonly IDefinitionStore _defs;
    private readonly MonsterWeaponGenerator? _weaponGen;
    private readonly Random _rng;

    public MonsterSpawner(IReadOnlyList<MonsterConfig> species, IDefinitionStore defs, int seed,
        ItemStorageService? itemStorage = null,
        int maxMonstersPerRoom = 10, int maxMonstersPerCorridor = 3,
        int baseBudget = MonsterBudget.BaseBudget, int maxPerLevelOverride = 0)
    {
        _species = species;
        _defs = defs;
        _rng = new Random(seed);
        _weaponGen = itemStorage is not null ? new MonsterWeaponGenerator(defs, itemStorage, seed) : null;
        _maxMonstersPerRoom = maxMonstersPerRoom;
        _maxMonstersPerCorridor = maxMonstersPerCorridor;
        _baseBudget = baseBudget;
        _maxPerLevelOverride = maxPerLevelOverride;
    }

    /// <summary>
    /// Spawns monsters for a given dungeon level using the budget system.
    /// Allocates desired counts per room/corridor first, then fills within budget.
    /// </summary>
    public List<MonsterInstance> SpawnForLevel(
        IReadOnlyList<SphereDungeonLayout.RoomInfo> rooms,
        IReadOnlyList<SphereDungeonLayout.CorridorInfo> corridors,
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
            speciesCounts.TryGetValue(m.SpeciesId, out var c);
            speciesCounts[m.SpeciesId] = c + 1;
        }

        // Compute level budget
        var budget = MonsterBudget.ComputeLevelBudget(depthLevel, _rng, _baseBudget);
        var spent = 0;

        System.Diagnostics.Debug.WriteLine(
            $"[MonsterSpawner] Depth {depthLevel}: budget={budget}, rooms={rooms.Count}, corridors={corridors.Count}");

        // Phase 1: Allocate desired monster counts per room and corridor
        var roomAllocations = new List<(SphereDungeonLayout.RoomInfo Room, int Count)>();
        foreach (var room in rooms)
        {
            if (room.LevelIndex != depthLevel) continue;
            var count = _rng.Next(0, _maxMonstersPerRoom + 1); // 0–max
            if (count > 0) roomAllocations.Add((room, count));
        }

        var corridorAllocations = new List<(SphereDungeonLayout.CorridorInfo Corridor, int Count)>();
        foreach (var corridor in corridors)
        {
            if (corridor.LevelIndex != depthLevel) continue;
            var count = _rng.Next(0, _maxMonstersPerCorridor + 1); // 0–max
            if (count > 0) corridorAllocations.Add((corridor, count));
        }

        // Phase 2: Fill rooms within budget
        foreach (var (room, desired) in roomAllocations)
        {
            for (var i = 0; i < desired; i++)
            {
                var config = PickSpecies(depthLevel, speciesCounts);
                if (config is null) break;

                var monster = CreateMonster(config, depthLevel,
                    room.CenterAbsX, room.CenterAbsY, Math.Max(1, room.RadiusTiles - 1),
                    isCorridorSpawn: false, room);

                var cost = ComputeMonsterCost(monster);
                if (!MonsterBudget.CanAfford(budget, spent, cost))
                    break;

                monster.ResolveSurfaceHardness(_defs);
                _weaponGen?.GenerateAndEquip(monster);

                spawned.Add(monster);
                spent += cost;
                speciesCounts.TryGetValue(config.SpeciesId, out var cur);
                speciesCounts[config.SpeciesId] = cur + 1;
            }
        }

        // Phase 3: Fill corridors within budget
        foreach (var (corridor, desired) in corridorAllocations)
        {
            for (var i = 0; i < desired; i++)
            {
                var config = PickSpecies(depthLevel, speciesCounts);
                if (config is null) break;

                // Spawn along the corridor's length
                var fraction = (float)_rng.NextDouble();
                float cx, cy;
                if (corridor.Direction is CardinalDirection.North or CardinalDirection.South)
                {
                    cx = corridor.StartAbsX + (float)(_rng.NextDouble() - 0.5) * corridor.Width;
                    cy = corridor.StartAbsY + fraction * corridor.Length;
                }
                else
                {
                    cx = corridor.StartAbsX + fraction * corridor.Length;
                    cy = corridor.StartAbsY + (float)(_rng.NextDouble() - 0.5) * corridor.Width;
                }

                var monster = CreateMonster(config, depthLevel,
                    (long)cx, (long)cy, spreadRadius: 0,
                    isCorridorSpawn: true, originRoom: null);

                var cost = ComputeMonsterCost(monster);
                if (!MonsterBudget.CanAfford(budget, spent, cost))
                    break;

                monster.ResolveSurfaceHardness(_defs);
                _weaponGen?.GenerateAndEquip(monster);

                spawned.Add(monster);
                spent += cost;
                speciesCounts.TryGetValue(config.SpeciesId, out var cur);
                speciesCounts[config.SpeciesId] = cur + 1;
            }
        }

        System.Diagnostics.Debug.WriteLine(
            $"[MonsterSpawner] Depth {depthLevel}: spawned={spawned.Count}, spent={spent}/{budget}");

        return spawned;
    }

    /// <summary>Picks a random eligible species config for the given depth level.</summary>
    private MonsterConfig? PickSpecies(int depthLevel, Dictionary<string, int> speciesCounts)
    {
        // Build eligible list
        var eligible = new List<MonsterConfig>();
        foreach (var config in _species)
        {
            if (depthLevel < config.MinDepthLevel) continue;
            speciesCounts.TryGetValue(config.SpeciesId, out var cur);
            var cap = _maxPerLevelOverride > 0 ? Math.Max(config.MaxPerLevel, _maxPerLevelOverride) : config.MaxPerLevel;
            if (cur >= cap) continue;
            eligible.Add(config);
        }

        return eligible.Count > 0 ? eligible[_rng.Next(eligible.Count)] : null;
    }

    /// <summary>Creates a monster instance with randomized health and depth-scaled stats.</summary>
    private MonsterInstance CreateMonster(MonsterConfig config, int depthLevel,
        long centerX, long centerY, int spreadRadius,
        bool isCorridorSpawn, SphereDungeonLayout.RoomInfo? originRoom)
    {
        var offsetX = spreadRadius > 0 ? (float)(_rng.NextDouble() - 0.5) * spreadRadius : 0f;
        var offsetY = spreadRadius > 0 ? (float)(_rng.NextDouble() - 0.5) * spreadRadius : 0f;

        // Random health in 50–150 range (spec 2.3.3)
        var health = 50f + (float)(_rng.NextDouble() * 100f);

        // Depth-scaled base stats (spec 2.5.1)
        var scaledStatMin = config.BaseStatMin + (int)(depthLevel * config.StatScalePerLevel);
        var scaledStatMax = Math.Max(scaledStatMin, config.BaseStatMax + (int)(depthLevel * config.StatScalePerLevel));
        var strength = (double)_rng.Next(scaledStatMin, scaledStatMax + 1);
        var dexterity = (double)_rng.Next(scaledStatMin, scaledStatMax + 1);
        var intelligence = (double)_rng.Next(scaledStatMin, scaledStatMax + 1);

        var monster = new MonsterInstance
        {
            SpeciesId = config.SpeciesId,
            Config = config,
            X = centerX + offsetX,
            Y = centerY + offsetY,
            DepthLevel = depthLevel,
            FacingAngle = (float)(_rng.NextDouble() * Math.PI * 2),
            // Character base fields
            Kind = CharacterKind.Monster,
            Name = config.DisplayName,
            Health = health,
            MaxHealth = health,
            BaseDamage = (float)config.BaseDamage,
            VisionRange = config.VisionRange,
            VisionArcDegrees = config.VisionArcDegrees,
            BodyMaterialId = new DefinitionId(config.BodyMaterialId),
            HealthRegenPerSecond = config.HealthRegenPerSecond,
            Strength = strength,
            Dexterity = dexterity,
            Intelligence = intelligence,
            // Stamina
            StaminaCurrent = config.BaseStamina,
            StaminaMax = config.BaseStamina,
            StaminaRegenPerSecond = config.StaminaRegenPerSecond,
            // Origin / spawn context
            IsCorridorSpawn = isCorridorSpawn,
            OriginRoomCenterX = originRoom.HasValue ? originRoom.Value.CenterAbsX : centerX + offsetX,
            OriginRoomCenterY = originRoom.HasValue ? originRoom.Value.CenterAbsY : centerY + offsetY,
            OriginRoomRadius = originRoom?.RadiusTiles ?? 2,
            // Monster-specific fields
            State = MonsterState.Alive,
            Behavior = AiBehavior.Wander,
            Tier = SimulationTier.Dormant
        };

        return monster;
    }

    /// <summary>Computes placement cost for budget tracking.</summary>
    private static int ComputeMonsterCost(MonsterInstance m)
    {
        return MonsterBudget.ComputeCost(
            m.Health, m.BaseDamage,
            m.Config?.SpeedTilesPerSecond ?? 3f,
            m.Strength, m.Dexterity, m.Intelligence);
    }
}
