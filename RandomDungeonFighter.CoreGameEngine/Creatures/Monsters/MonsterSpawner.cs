using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Items.Assembly;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Generation;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;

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
    private readonly IDefinitionStore _defs;
    private readonly ItemGenerator? _itemGenerator;
    private readonly CreatureEquipmentService? _creatureEquipment;
    private readonly WeaponGenerationProfile? _weaponProfile;
    private readonly ArmourGenerationProfile? _armourProfile;
    private readonly ContainerGenerationProfile? _containerProfile;
    private readonly Random _rng;
    private readonly SpeciesBodyGenerator _bodyGenerator = new();
    private readonly HashSet<string> _usedMonsterNames = new();

    public MonsterSpawner(SpeciesDefinitionStore speciesStore, IDefinitionStore defs, int seed,
        ItemStorageService? itemStorage = null, EquipService? equipService = null,
        int maxMonstersPerRoom = 10, int maxMonstersPerCorridor = 3,
        int baseBudget = MonsterBudget.BaseBudget, int maxPerLevelOverride = 0)
    {
        _speciesStore = speciesStore;
        _defs = defs;
        _rng = new Random(seed);

        if (itemStorage is not null)
        {
            _itemGenerator = new ItemGenerator(defs, seed);

            var weaponParts = WeaponPartCandidates.FromDefinitionStore(defs);
            var weaponMaterials = WeaponMaterialCandidates.FromDefinitionStore(defs);
            _weaponProfile = new WeaponGenerationProfile(
                weaponParts.StructuralWeaponFrames,
                weaponParts.FinishingWeaponStriking,
                weaponMaterials);

            var containerParts = ContainerPartCandidates.FromDefinitionStore(defs);
            var containerMaterials = ContainerMaterialCandidates.FromDefinitionStore(defs);
            _containerProfile = new ContainerGenerationProfile(containerParts, containerMaterials);

            var strategies = new List<IEquipStrategy>
            {
                new WeaponEquipStrategy(),
                new ContainerEquipStrategy()
            };

            if (equipService is not null)
            {
                _armourProfile = new ArmourGenerationProfile();
                ArmourPartEquipBinding.ApplyStandardWearLayerResolver(equipService);
                strategies.Add(new ArmourEquipStrategy(defs, equipService));
            }

            _creatureEquipment = new CreatureEquipmentService(itemStorage, strategies);
        }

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

                var monster = CreateMonster(speciesId, depthLevel, room.DungeonIndex,
                    room.CenterAbsX, room.CenterAbsY, Math.Max(1, room.RadiusTiles - 1),
                    isCorridorSpawn: false, room);

                var cost = ComputeMonsterCost(monster);
                if (!MonsterBudget.CanAfford(budget, spent, cost))
                    break;

                monster.ResolveSurfaceHardness(_defs);
                EquipCreature(monster, _speciesStore.GetSpecies(speciesId));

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

                var monster = CreateMonster(speciesId, depthLevel, corridor.DungeonIndex,
                    (long)cx, (long)cy, spreadRadius: 0,
                    isCorridorSpawn: true, originRoom: null);

                var cost = ComputeMonsterCost(monster);
                if (!MonsterBudget.CanAfford(budget, spent, cost))
                    break;

                monster.ResolveSurfaceHardness(_defs);
                EquipCreature(monster, _speciesStore.GetSpecies(speciesId));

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

    /// <summary>Creates a monster instance with randomized health and depth-scaled stats.</summary>
    private MonsterInstance CreateMonster(string speciesId, int depthLevel, int dungeonIndex,
        long centerX, long centerY, int spreadRadius,
        bool isCorridorSpawn, SphereDungeonLayout.RoomInfo? originRoom)
    {
        var speciesDef = _speciesStore.GetSpecies(speciesId);
        var spawnProfile = _speciesStore.GetSpawnProfile(speciesId);
        var combatProfile = _speciesStore.GetCombatProfile(speciesId);

        var offsetX = spreadRadius > 0 ? (float)(_rng.NextDouble() - 0.5) * spreadRadius : 0f;
        var offsetY = spreadRadius > 0 ? (float)(_rng.NextDouble() - 0.5) * spreadRadius : 0f;

        // Random health in 50–150 range (spec 2.3.3)
        var health = 50f + (float)(_rng.NextDouble() * 100f);

        // Depth-scaled base stats (spec 2.5.1)
        var scaledStatMin = spawnProfile.BaseStatMin + (int)(depthLevel * spawnProfile.StatScalePerLevel);
        var scaledStatMax = Math.Max(scaledStatMin, spawnProfile.BaseStatMax + (int)(depthLevel * spawnProfile.StatScalePerLevel));
        var strength = (double)_rng.Next(scaledStatMin, scaledStatMax + 1);
        var dexterity = (double)_rng.Next(scaledStatMin, scaledStatMax + 1);
        var intelligence = (double)_rng.Next(scaledStatMin, scaledStatMax + 1);

        var monster = new MonsterInstance
        {
            SpeciesId = speciesId,
            X = centerX + offsetX,
            Y = centerY + offsetY,
            DepthLevel = depthLevel,
            DungeonIndex = dungeonIndex,
            FacingAngle = (float)(_rng.NextDouble() * Math.PI * 2),
            // Character base fields
            Kind = CharacterKind.Monster,
            Name = speciesDef.DisplayName,
            Health = health,
            MaxHealth = health,
            BaseDamage = (float)combatProfile.BaseDamage,
            VisionRange = combatProfile.VisionRange,
            VisionArcDegrees = combatProfile.VisionArcDegrees,
            BodyMaterialId = speciesDef.DefaultBodyMaterialId,
            HealthRegenPerSecond = spawnProfile.HealthRegenPerSecond,
            Strength = strength,
            Dexterity = dexterity,
            Intelligence = intelligence,
            // Stamina
            StaminaCurrent = spawnProfile.BaseStamina,
            StaminaMax = spawnProfile.BaseStamina,
            StaminaRegenPerSecond = spawnProfile.StaminaRegenPerSecond,
            // Origin / spawn context
            IsCorridorSpawn = isCorridorSpawn,
            OriginRoomCenterX = originRoom.HasValue ? originRoom.Value.CenterAbsX : centerX + offsetX,
            OriginRoomCenterY = originRoom.HasValue ? originRoom.Value.CenterAbsY : centerY + offsetY,
            OriginRoomRadius = originRoom?.RadiusTiles ?? 2,
            // Monster-specific fields
            State = MonsterState.Alive,
            Behavior = AiBehavior.Wander,
            Tier = SimulationTier.Dormant,
            // Runtime properties
            SpeedTilesPerSecond = spawnProfile.SpeedTilesPerSecond,
            AttackCooldownDuration = combatProfile.AttackCooldown,
            AttackRange = combatProfile.AttackRange,
            SpritePrefix = spawnProfile.SpritePrefix,
            DeadSpritePath = spawnProfile.DeadSpritePath,
            LootMaterialId = combatProfile.LootMaterialId,
            LootCount = combatProfile.LootCount,
            CollisionRadius = spawnProfile.CollisionRadius,
        };

        // Generate body parts from SpeciesDefinition
        var bodySeed = _rng.Next();
        Func<DefinitionId, double>? densityResolver = null;
        if (_defs is not null)
            densityResolver = matId => _defs.TryGetMaterial(matId, out var mat) ? mat.BaseProps.Density : 1000.0;

        var bodyParts = _bodyGenerator.Generate(speciesDef, bodySeed, densityResolver);
        monster.SetBodyParts(bodyParts);

        // Set species-specific blood colour (dark olive-green for orcs)
        if (speciesId.StartsWith("orc", StringComparison.OrdinalIgnoreCase))
            monster.Blood.BloodColorPacked = 0x2D5A1EFF;

        TorsoCollisionBounds.ApplyToEntityFromBodyParts(monster, bodyParts, spawnProfile.CollisionRadius);

        // Override display name with a unique 1-part orc name
        var uniqueName = OrcNameGenerator.GenerateMonsterName(_rng, _usedMonsterNames);
        monster.Name = uniqueName;

        return monster;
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
        var speciesDef = _speciesStore.GetSpecies(bossSpeciesId);
        var spawnProfile = _speciesStore.GetSpawnProfile(bossSpeciesId);
        var combatProfile = _speciesStore.GetCombatProfile(bossSpeciesId);

        var health = (float)(spawnProfile.BaseHealth + _rng.NextDouble() * spawnProfile.BaseHealth * 0.2);

        var scaledStatMin = spawnProfile.BaseStatMin + (int)(depthLevel * spawnProfile.StatScalePerLevel);
        var scaledStatMax = Math.Max(scaledStatMin, spawnProfile.BaseStatMax + (int)(depthLevel * spawnProfile.StatScalePerLevel));
        var strength = (double)_rng.Next(scaledStatMin, scaledStatMax + 1);
        var dexterity = (double)_rng.Next(scaledStatMin, scaledStatMax + 1);
        var intelligence = (double)_rng.Next(scaledStatMin, scaledStatMax + 1);

        var boss = new MonsterInstance
        {
            SpeciesId = bossSpeciesId,
            MonsterTier = MonsterTier.Boss,
            X = bossRoom.CenterAbsX,
            Y = bossRoom.CenterAbsY,
            DepthLevel = depthLevel,
            FacingAngle = (float)(_rng.NextDouble() * Math.PI * 2),
            Kind = CharacterKind.Monster,
            Name = bossName,
            Health = health,
            MaxHealth = health,
            BaseDamage = (float)combatProfile.BaseDamage,
            VisionRange = combatProfile.VisionRange,
            VisionArcDegrees = combatProfile.VisionArcDegrees,
            BodyMaterialId = speciesDef.DefaultBodyMaterialId,
            HealthRegenPerSecond = spawnProfile.HealthRegenPerSecond,
            Strength = strength,
            Dexterity = dexterity,
            Intelligence = intelligence,
            StaminaCurrent = spawnProfile.BaseStamina,
            StaminaMax = spawnProfile.BaseStamina,
            StaminaRegenPerSecond = spawnProfile.StaminaRegenPerSecond,
            IsCorridorSpawn = false,
            OriginRoomCenterX = bossRoom.CenterAbsX,
            OriginRoomCenterY = bossRoom.CenterAbsY,
            OriginRoomRadius = bossRoom.RadiusTiles,
            State = MonsterState.Alive,
            Behavior = AiBehavior.Wander,
            Tier = SimulationTier.Dormant,
            SpeedTilesPerSecond = spawnProfile.SpeedTilesPerSecond,
            AttackCooldownDuration = combatProfile.AttackCooldown,
            AttackRange = combatProfile.AttackRange,
            SpritePrefix = spawnProfile.SpritePrefix,
            DeadSpritePath = spawnProfile.DeadSpritePath,
            LootMaterialId = combatProfile.LootMaterialId,
            LootCount = combatProfile.LootCount,
            CollisionRadius = spawnProfile.CollisionRadius,
        };

        var bodySeed = _rng.Next();
        Func<DefinitionId, double>? densityResolver = null;
        if (_defs is not null)
            densityResolver = matId => _defs.TryGetMaterial(matId, out var mat) ? mat.BaseProps.Density : 1000.0;

        var bodyParts = _bodyGenerator.Generate(speciesDef, bodySeed, densityResolver);
        boss.SetBodyParts(bodyParts);

        // Boss orcs bleed dark olive-green
        boss.Blood.BloodColorPacked = 0x2D5A1EFF;

        TorsoCollisionBounds.ApplyToEntityFromBodyParts(boss, bodyParts, spawnProfile.CollisionRadius);

        boss.DungeonIndex = bossRoom.DungeonIndex;
        boss.ResolveSurfaceHardness(_defs);
        EquipCreature(boss, speciesDef);

        return boss;
    }

    /// <summary>
    /// Generates and equips weapons and armour on the creature using the
    /// unified <see cref="ItemGenerator"/> and <see cref="CreatureEquipmentService"/>.
    /// </summary>
    private void EquipCreature(MonsterInstance creature, SpeciesDefinition? speciesDef)
    {
        if (_itemGenerator is null || _creatureEquipment is null)
            return;

        if (_weaponProfile is not null)
        {
            var weapons = _itemGenerator.Generate(creature.Id, _weaponProfile);
            _creatureEquipment.EquipGeneratedItems(creature, weapons, speciesDef);
        }

        if (_armourProfile is not null)
        {
            var armour = _itemGenerator.Generate(creature.Id, _armourProfile);
            _creatureEquipment.EquipGeneratedItems(creature, armour, speciesDef);
        }

        if (_containerProfile is not null)
        {
            var containers = _itemGenerator.Generate(creature.Id, _containerProfile);
            _creatureEquipment.EquipGeneratedItems(creature, containers, speciesDef);
        }
    }

    /// <summary>Computes placement cost for budget tracking.</summary>
    private static int ComputeMonsterCost(MonsterInstance m)
    {
        return MonsterBudget.ComputeCost(
            m.Health, m.BaseDamage,
            m.SpeedTilesPerSecond,
            m.Strength, m.Dexterity, m.Intelligence);
    }
}
