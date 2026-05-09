using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Creatures;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;

namespace RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;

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

    private readonly SpeciesDefinitionStore _speciesStore;
    private readonly CreatureFactory _creatureFactory;
    private readonly bool _applyDungeonEquipment;
    private readonly Random _rng;
    private readonly HashSet<string> _usedMonsterNames = new();

    public MonsterSpawner(SpeciesDefinitionStore speciesStore, IDefinitionStore defs, int seed,
        ItemStorageService? itemStorage = null, EquipService? equipService = null,
        int maxMonstersPerRoom = 10, int maxMonstersPerCorridor = 3,
        int baseBudget = MonsterBudget.BaseBudget, int maxPerLevelOverride = 0)
    {
        _speciesStore = speciesStore;
        _rng = new Random(seed);

        _applyDungeonEquipment = itemStorage is not null && equipService is not null;
        _creatureFactory = new CreatureFactory(speciesStore, defs, itemStorage, equipService, seed);

        _maxMonstersPerRoom = maxMonstersPerRoom;
        _maxMonstersPerCorridor = maxMonstersPerCorridor;
        _baseBudget = baseBudget;
        _maxPerLevelOverride = maxPerLevelOverride;
    }

    /// <summary>
    /// Spawns monsters for a given dungeon level using the budget system.
    /// Allocates desired counts per room/corridor first, then fills within budget.
    /// </summary>
    /// <param name="excludeRoomId">Optional room ID to exclude from spawning (e.g. boss room).</param>
    public List<MonsterInstance> SpawnForLevel(
        IReadOnlyList<SphereDungeonLayout.RoomInfo> rooms,
        IReadOnlyList<SphereDungeonLayout.CorridorInfo> corridors,
        int depthLevel,
        IReadOnlyList<MonsterInstance> existingMonsters,
        int? excludeRoomId = null)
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
            if (excludeRoomId.HasValue && room.Id == excludeRoomId.Value) continue;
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
                var speciesId = PickSpecies(depthLevel, speciesCounts);
                if (speciesId is null) break;

                var monster = CreateDungeonMonster(speciesId, depthLevel, room.DungeonIndex,
                    room.CenterAbsX, room.CenterAbsY, Math.Max(1, room.RadiusTiles - 1),
                    isCorridorSpawn: false, room);

                var cost = ComputeMonsterCost(monster);
                if (!MonsterBudget.CanAfford(budget, spent, cost))
                    break;

                spawned.Add(monster);
                spent += cost;
                speciesCounts.TryGetValue(speciesId, out var cur);
                speciesCounts[speciesId] = cur + 1;
            }
        }

        // Phase 3: Fill corridors within budget
        foreach (var (corridor, desired) in corridorAllocations)
        {
            for (var i = 0; i < desired; i++)
            {
                var speciesId = PickSpecies(depthLevel, speciesCounts);
                if (speciesId is null) break;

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

                var monster = CreateDungeonMonster(speciesId, depthLevel, corridor.DungeonIndex,
                    (long)cx, (long)cy, spreadRadius: 0,
                    isCorridorSpawn: true, originRoom: null);

                var cost = ComputeMonsterCost(monster);
                if (!MonsterBudget.CanAfford(budget, spent, cost))
                    break;

                spawned.Add(monster);
                spent += cost;
                speciesCounts.TryGetValue(speciesId, out var cur);
                speciesCounts[speciesId] = cur + 1;
            }
        }

        System.Diagnostics.Debug.WriteLine(
            $"[MonsterSpawner] Depth {depthLevel}: spawned={spawned.Count}, spent={spent}/{budget}");

        return spawned;
    }

    /// <summary>Picks a random eligible species ID for the given depth level using weighted SpawnChance.</summary>
    private string? PickSpecies(int depthLevel, Dictionary<string, int> speciesCounts)
    {
        // Build a weighted pool: each eligible species contributes its SpawnChance as weight.
        // Species with SpawnChance == 0 are excluded entirely (no content assets yet).
        var pool = new List<(string SpeciesId, float Weight)>();
        float totalWeight = 0f;

        foreach (var speciesDef in _speciesStore.AllSpecies)
        {
            var sp = _speciesStore.GetSpawnProfile(speciesDef.SpeciesId);

            if (sp.SpawnChance <= 0f) continue;
            if (depthLevel < sp.MinDepthLevel) continue;
            speciesCounts.TryGetValue(speciesDef.SpeciesId, out var cur);
            var cap = _maxPerLevelOverride > 0 ? Math.Max(sp.MaxPerLevel, _maxPerLevelOverride) : sp.MaxPerLevel;
            if (cur >= cap) continue;

            pool.Add((speciesDef.SpeciesId, sp.SpawnChance));
            totalWeight += sp.SpawnChance;
        }

        if (pool.Count == 0 || totalWeight <= 0f)
            return null;

        // Weighted random pick
        var roll = (float)_rng.NextDouble() * totalWeight;
        foreach (var (speciesId, weight) in pool)
        {
            roll -= weight;
            if (roll <= 0f)
                return speciesId;
        }

        // Fallback (floating-point edge case)
        return pool[^1].SpeciesId;
    }

    /// <summary>Creates a monster instance with depth-scaled stats and procedural dungeon equipment when available.</summary>
    private MonsterInstance CreateDungeonMonster(string speciesId, int depthLevel, int dungeonIndex,
        long centerX, long centerY, int spreadRadius,
        bool isCorridorSpawn, SphereDungeonLayout.RoomInfo? originRoom)
    {
        var spawnProfile = _speciesStore.GetSpawnProfile(speciesId);

        var offsetX = spreadRadius > 0 ? (float)(_rng.NextDouble() - 0.5) * spreadRadius : 0f;
        var offsetY = spreadRadius > 0 ? (float)(_rng.NextDouble() - 0.5) * spreadRadius : 0f;

        // Depth-scaled base stats (spec 2.5.1)
        var scaledStatMin = spawnProfile.BaseStatMin + (int)(depthLevel * spawnProfile.StatScalePerLevel);
        var scaledStatMax = Math.Max(scaledStatMin, spawnProfile.BaseStatMax + (int)(depthLevel * spawnProfile.StatScalePerLevel));
        var strength = (double)_rng.Next(scaledStatMin, scaledStatMax + 1);
        var dexterity = (double)_rng.Next(scaledStatMin, scaledStatMax + 1);
        var intelligence = (double)_rng.Next(scaledStatMin, scaledStatMax + 1);

        var blueprint = new CreatureBlueprint(
            Kind: CharacterKind.Monster,
            SpeciesId: speciesId,
            NameMode: CreatureNameMode.UniqueMonsterOrc,
            Strength: strength,
            Dexterity: dexterity,
            Intelligence: intelligence,
            StaminaMax: 0.0,
            StaminaRegenScale: 1.0,
            X: centerX + offsetX,
            Y: centerY + offsetY,
            DepthLevel: depthLevel,
            DungeonIndex: dungeonIndex,
            FacingAngle: (float)(_rng.NextDouble() * Math.PI * 2),
            HealthRegenPerSecond: spawnProfile.HealthRegenPerSecond,
            IsCorridorSpawn: isCorridorSpawn,
            OriginRoomCenterX: originRoom.HasValue ? originRoom.Value.CenterAbsX : centerX + offsetX,
            OriginRoomCenterY: originRoom.HasValue ? originRoom.Value.CenterAbsY : centerY + offsetY,
            OriginRoomRadius: originRoom?.RadiusTiles ?? 2,
            SpeedTilesPerSecond: spawnProfile.SpeedTilesPerSecond,
            WeaponMode: CreatureWeaponEquipmentMode.Procedural,
            WeaponProceduralSeedOffset: _rng.Next(),
            ArmourMode: CreatureArmourEquipmentMode.None,
            ProceduralContainers: false,
            ApplyDungeonProceduralKit: _applyDungeonEquipment);

        return _creatureFactory.CreateMonster(blueprint, _rng, _usedMonsterNames);
    }

    /// <summary>
    /// Spawns a boss-tier monster at the centre of the given boss room.
    /// Uses the <c>orc_boss</c> species with larger body parts and higher stats.
    /// </summary>
    public MonsterInstance SpawnBoss(
        SphereDungeonLayout.RoomInfo bossRoom,
        int depthLevel,
        string bossName)
    {
        const string bossSpeciesId = "orc_boss";
        var spawnProfile = _speciesStore.GetSpawnProfile(bossSpeciesId);

        var scaledStatMin = spawnProfile.BaseStatMin + (int)(depthLevel * spawnProfile.StatScalePerLevel);
        var scaledStatMax = Math.Max(scaledStatMin, spawnProfile.BaseStatMax + (int)(depthLevel * spawnProfile.StatScalePerLevel));
        var strength = (double)_rng.Next(scaledStatMin, scaledStatMax + 1);
        var dexterity = (double)_rng.Next(scaledStatMin, scaledStatMax + 1);
        var intelligence = (double)_rng.Next(scaledStatMin, scaledStatMax + 1);

        var blueprint = new CreatureBlueprint(
            Kind: CharacterKind.Monster,
            SpeciesId: bossSpeciesId,
            FixedName: bossName,
            NameMode: CreatureNameMode.Fixed,
            Strength: strength,
            Dexterity: dexterity,
            Intelligence: intelligence,
            StaminaMax: 0.0,
            MonsterTier: MonsterTier.Boss,
            X: bossRoom.CenterAbsX,
            Y: bossRoom.CenterAbsY,
            DepthLevel: depthLevel,
            DungeonIndex: bossRoom.DungeonIndex,
            FacingAngle: (float)(_rng.NextDouble() * Math.PI * 2),
            HealthRegenPerSecond: spawnProfile.HealthRegenPerSecond,
            IsCorridorSpawn: false,
            OriginRoomCenterX: bossRoom.CenterAbsX,
            OriginRoomCenterY: bossRoom.CenterAbsY,
            OriginRoomRadius: bossRoom.RadiusTiles,
            SpeedTilesPerSecond: spawnProfile.SpeedTilesPerSecond,
            WeaponMode: CreatureWeaponEquipmentMode.Procedural,
            WeaponProceduralSeedOffset: _rng.Next(),
            ArmourMode: CreatureArmourEquipmentMode.None,
            ProceduralContainers: false,
            ApplyDungeonProceduralKit: _applyDungeonEquipment);

        return _creatureFactory.CreateMonster(blueprint, _rng, _usedMonsterNames);
    }

    /// <summary>Computes placement cost for budget tracking (blood volume proxies legacy HP band).</summary>
    private static int ComputeMonsterCost(MonsterInstance m)
    {
        var vitality = m.Blood.TotalVolume > 0
            ? Math.Min(150.0, m.Blood.TotalVolume / 40.0)
            : 100.0;

        return MonsterBudget.ComputeCost(
            vitality, m.BaseDamage,
            m.SpeedTilesPerSecond,
            m.Strength, m.Dexterity, m.Intelligence);
    }
}
