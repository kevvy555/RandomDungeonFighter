using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.CoreGameEngine.Monsters;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Services;

namespace RandomDungeonFighter.CoreGameEngine.Arena;

/// <summary>
/// Builds temporary <see cref="Character"/> (player) and <see cref="MonsterInstance"/>
/// entities from an <see cref="ArenaConfig"/>. These are fully functional combat-ready
/// creatures with body parts, weapons, and armour — but are never persisted to
/// <c>CharacterService</c> or saved state.
/// </summary>
public sealed class ArenaCharacterFactory
{
    private readonly SpeciesDefinitionStore _speciesStore;
    private readonly IDefinitionStore _defs;
    private readonly ItemStorageService _itemStorage;
    private readonly EquipService _equipService;
    private readonly SpeciesBodyGenerator _bodyGenerator = new();

    public ArenaCharacterFactory(
        SpeciesDefinitionStore speciesStore,
        IDefinitionStore defs,
        ItemStorageService itemStorage,
        EquipService equipService)
    {
        _speciesStore = speciesStore ?? throw new ArgumentNullException(nameof(speciesStore));
        _defs = defs ?? throw new ArgumentNullException(nameof(defs));
        _itemStorage = itemStorage ?? throw new ArgumentNullException(nameof(itemStorage));
        _equipService = equipService ?? throw new ArgumentNullException(nameof(equipService));
    }

    /// <summary>
    /// Creates a temporary player character from the arena config.
    /// Body parts, stats, weapon, and armour are all derived from config values.
    /// </summary>
    public Character CreatePlayer(ArenaConfig config, EntityId characterId)
    {
        var speciesDef = _speciesStore.GetSpecies(config.PlayerSpeciesId);
        var rng = new Random(config.Seed);

        var player = new Character
        {
            Id = characterId,
            SpeciesId = config.PlayerSpeciesId,
            Name = "Arena Fighter",
            Kind = CharacterKind.Player,
            BodyMaterialId = speciesDef.DefaultBodyMaterialId,

            // Stats from config
            Strength = config.PlayerStrength,
            Dexterity = config.PlayerDexterity,
            HealthRegenPerSecond = config.PlayerHealthRegen,
            StaminaCurrent = config.PlayerStaminaMax,
            StaminaMax = config.PlayerStaminaMax,
        };

        // Generate body parts
        var bodySeed = rng.Next();
        Func<DefinitionId, double>? densityResolver = CreateDensityResolver();
        var bodyParts = _bodyGenerator.Generate(speciesDef, bodySeed, densityResolver);
        player.SetBodyParts(bodyParts);
        player.InitialiseHandSlots(speciesDef.HandCount);

        // Override blood volume if specified
        if (config.PlayerMaxBloodVolume > 0.0)
        {
            player.Blood = new BloodState
            {
                TotalVolume = config.PlayerMaxBloodVolume,
                CurrentVolume = config.PlayerMaxBloodVolume,
                Type = player.Blood.Type,
                BloodColorPacked = player.Blood.BloodColorPacked
            };
        }

        // Resolve surface hardness
        player.ResolveSurfaceHardness(_defs);

        // Weapon
        GenerateAndEquipWeapon(
            player,
            config.PlayerWeaponStructuralPartId,
            config.PlayerWeaponFinishingPartId,
            config.PlayerWeaponMaterial,
            config.Seed);

        // Armour
        GenerateAndEquipArmour(
            player,
            config.PlayerArmourCoveragePercent,
            config.PlayerArmourMaterial,
            speciesDef,
            config.Seed);

        return player;
    }

    /// <summary>
    /// Creates a list of identically configured monsters from the arena config.
    /// Each monster is fully equipped and positioned at the given room centre.
    /// </summary>
    public List<MonsterInstance> CreateMonsters(ArenaConfig config, float roomCenterX, float roomCenterY, int roomRadius)
    {
        var monsters = new List<MonsterInstance>(config.MonsterCount);
        var speciesDef = _speciesStore.GetSpecies(config.MonsterSpeciesId);
        var combatProfile = _speciesStore.GetCombatProfile(config.MonsterSpeciesId);
        var spawnProfile = _speciesStore.GetSpawnProfile(config.MonsterSpeciesId);
        var rng = new Random(config.Seed + 1000); // offset from player seed

        for (int i = 0; i < config.MonsterCount; i++)
        {
            var offsetX = (float)(rng.NextDouble() - 0.5) * Math.Max(1, roomRadius - 1);
            var offsetY = (float)(rng.NextDouble() - 0.5) * Math.Max(1, roomRadius - 1);

            var baseDamage = config.MonsterBaseDamageOverride ?? combatProfile.BaseDamage;
            var attackCooldown = config.MonsterAttackCooldownOverride ?? combatProfile.AttackCooldown;
            var attackRange = config.MonsterAttackRangeOverride ?? combatProfile.AttackRange;

            var monster = new MonsterInstance
            {
                SpeciesId = config.MonsterSpeciesId,
                MonsterTier = config.MonsterTier,
                X = roomCenterX + offsetX,
                Y = roomCenterY + offsetY,
                DepthLevel = 0,
                DungeonIndex = 0,
                FacingAngle = (float)(rng.NextDouble() * Math.PI * 2),
                Kind = CharacterKind.Monster,
                Name = $"{speciesDef.DisplayName} {i + 1}",
                BaseDamage = (float)baseDamage,
                VisionRange = combatProfile.VisionRange,
                VisionArcDegrees = combatProfile.VisionArcDegrees,
                BodyMaterialId = speciesDef.DefaultBodyMaterialId,
                HealthRegenPerSecond = spawnProfile.HealthRegenPerSecond,
                Strength = 10.0,
                Dexterity = 10.0,
                Intelligence = 10.0,
                StaminaCurrent = spawnProfile.BaseStamina,
                StaminaMax = spawnProfile.BaseStamina,
                StaminaRegenPerSecond = spawnProfile.StaminaRegenPerSecond,
                // Origin / spawn context
                IsCorridorSpawn = false,
                OriginRoomCenterX = roomCenterX,
                OriginRoomCenterY = roomCenterY,
                OriginRoomRadius = roomRadius,
                // State
                State = MonsterState.Alive,
                Behavior = AiBehavior.Wander,
                Tier = SimulationTier.Full,
                EverActivated = true,
                // Runtime combat
                SpeedTilesPerSecond = config.MonsterSpeed,
                AttackCooldownDuration = attackCooldown,
                AttackRange = attackRange,
                SpritePrefix = spawnProfile.SpritePrefix,
                DeadSpritePath = spawnProfile.DeadSpritePath,
                LootMaterialId = combatProfile.LootMaterialId,
                LootCount = combatProfile.LootCount,
                CollisionRadius = spawnProfile.CollisionRadius,
            };

            // Generate body parts
            var bodySeed = rng.Next();
            Func<DefinitionId, double>? densityResolver = CreateDensityResolver();
            var bodyParts = _bodyGenerator.Generate(speciesDef, bodySeed, densityResolver);
            monster.SetBodyParts(bodyParts);
            monster.InitialiseHandSlots(speciesDef.HandCount);

            // Green blood for orcs
            if (config.MonsterSpeciesId.StartsWith("orc", StringComparison.OrdinalIgnoreCase))
                monster.Blood.BloodColorPacked = 0x00FF00FF;

            // Collision radius from body
            monster.CollisionRadius = ComputeCollisionRadiusFromBody(bodyParts, spawnProfile.CollisionRadius);

            monster.ResolveSurfaceHardness(_defs);

            // Weapon
            if (config.MonsterWeaponMode == ArenaWeaponMode.Specific)
            {
                GenerateAndEquipWeapon(
                    monster,
                    config.MonsterWeaponStructuralPartId,
                    config.MonsterWeaponFinishingPartId,
                    config.MonsterWeaponMaterial,
                    config.Seed + i + 2000);
            }
            else
            {
                var weaponGen = new MonsterWeaponGenerator(_defs, _itemStorage, config.Seed + i + 2000);
                weaponGen.GenerateAndEquip(monster);
            }

            // Armour
            GenerateAndEquipArmour(
                monster,
                config.MonsterArmourCoveragePercent,
                config.MonsterArmourMaterial,
                speciesDef,
                config.Seed + i + 3000);

            monsters.Add(monster);
        }

        return monsters;
    }

    // ── Private helpers ────────────────────────────────────────────────

    /// <summary>
    /// Generates a specific weapon (structural + finishing part + material) and equips it
    /// on the creature's main hand.
    /// </summary>
    private void GenerateAndEquipWeapon(
        CreatureEntity creature,
        string structuralPartId,
        string finishingPartId,
        string materialId,
        int seed)
    {
        var structDefId = new DefinitionId(structuralPartId);
        var finishDefId = new DefinitionId(finishingPartId);
        var matDefId = new DefinitionId(materialId);

        if (!_defs.TryGetPart(structDefId, out var structDef) ||
            !_defs.TryGetPart(finishDefId, out var finishDef))
            return;

        if (!_defs.TryGetMaterial(matDefId, out _))
            matDefId = new DefinitionId("mat_iron");

        var rng = new Random(seed);
        var mq = 50 + rng.Next(51);

        // Create root structural part
        var rootPartId = EntityId.New();
        var rootPart = new ItemPartComponent(
            rootPartId,
            structDefId,
            matDefId,
            mq,
            aq: 50,
            Transform3D.From2D(new Transform2D(0, 0, 0, 1, 1)),
            new DurabilityState(1.0),
            new InstabilityState(0),
            width: structDef.DefaultWidth,
            height: structDef.DefaultHeight,
            depth: structDef.DefaultDepth);

        // Create finishing part
        var finishPartId = EntityId.New();
        var finishPart = new ItemPartComponent(
            finishPartId,
            finishDefId,
            matDefId,
            mq,
            aq: 50,
            Transform3D.From2D(new Transform2D(0, -(structDef.DefaultHeight * 0.5 + finishDef.DefaultHeight * 0.3), 0, 1, 1)),
            new DurabilityState(1.0),
            new InstabilityState(0),
            width: finishDef.DefaultWidth,
            height: finishDef.DefaultHeight,
            depth: finishDef.DefaultDepth);

        // Build the ItemInstance
        var itemId = EntityId.New();
        var item = new ItemInstance(
            new SchemaVersion(1),
            _defs.DefinitionVersion,
            itemId,
            rootPartId);

        item.Parts[rootPartId] = rootPart;
        item.Parts[finishPartId] = finishPart;

        // Connect finishing part to structural part's first Major anchor
        string? anchorSlot = null;
        foreach (var anchor in structDef.Anchors)
        {
            if (anchor.Kind == AnchorKind.Major)
            {
                anchorSlot = anchor.AnchorSlotId;
                break;
            }
        }

        item.Connections.Add(new ConnectionInstance(
            rootPartId,
            finishPartId,
            AnchorKind.Major,
            anchorSlot));

        item.OwnerCharacterId = creature.Id;
        item.LifecycleState = ItemLifecycleState.Finalized;
        item.Name = $"{finishDef.DisplayName} on {structDef.DisplayName}";

        _itemStorage.StoreItem(item);
        creature.TryHoldItem(item.ItemId);
    }

    /// <summary>
    /// Generates armour pieces based on coverage percentage and equips them.
    /// Coverage percent maps to how many of the 6 armour slots are filled.
    /// </summary>
    private void GenerateAndEquipArmour(
        CreatureEntity creature,
        int coveragePercent,
        string materialId,
        SpeciesDefinition speciesDef,
        int seed)
    {
        if (coveragePercent <= 0)
            return;

        var armourSlots = new[]
        {
            ("armour_chestplate", BodyPartType.Torso),
            ("armour_helmet", BodyPartType.Head),
            ("armour_pauldron", BodyPartType.UpperArm),
            ("armour_gauntlet", BodyPartType.LowerArm),
            ("armour_greave", BodyPartType.UpperLeg),
            ("armour_boot", BodyPartType.Foot),
        };

        var matDefId = new DefinitionId(materialId);
        if (!_defs.TryGetMaterial(matDefId, out _))
            matDefId = new DefinitionId("mat_iron");

        var rng = new Random(seed);
        var wearCaps = speciesDef.WearCapabilities;

        // Determine how many slots to fill based on coverage percent
        int slotsToFill = (int)Math.Ceiling(armourSlots.Length * (coveragePercent / 100.0));
        slotsToFill = Math.Clamp(slotsToFill, 0, armourSlots.Length);

        // Always fill in priority order (chestplate first, boots last)
        for (int i = 0; i < slotsToFill; i++)
        {
            var (partId, bodyPartType) = armourSlots[i];
            var defId = new DefinitionId(partId);

            if (!_defs.TryGetPart(defId, out var partDef))
                continue;

            var mq = 50 + rng.Next(51);

            var rootPartId = EntityId.New();
            var rootPart = new ItemPartComponent(
                rootPartId,
                defId,
                matDefId,
                mq,
                aq: 50,
                Transform3D.From2D(new Transform2D(0, 0, 0, 1, 1)),
                new DurabilityState(1.0),
                new InstabilityState(0),
                width: partDef.DefaultWidth,
                height: partDef.DefaultHeight,
                depth: partDef.DefaultDepth);

            var itemId = EntityId.New();
            var armourItem = new ItemInstance(
                new SchemaVersion(1),
                _defs.DefinitionVersion,
                itemId,
                rootPartId);

            armourItem.Parts[rootPartId] = rootPart;
            armourItem.OwnerCharacterId = creature.Id;
            armourItem.LifecycleState = ItemLifecycleState.Finalized;
            armourItem.IsWearable = true;
            armourItem.Name = partDef.DisplayName;

            // Find matching body part
            BodyPartComponent? targetPart = null;
            foreach (var bp in creature.BodyParts)
            {
                if (bp.PartType == bodyPartType && !bp.IsSevered && bp.ParentBodyPartId is null)
                {
                    targetPart = bp;
                    break;
                }
            }

            if (targetPart is null)
                continue;

            _itemStorage.StoreItem(armourItem);

            var materialCategory = ResolveMaterialCategory(armourItem);
            var result = _equipService.Equip(
                targetPart,
                armourItem.ItemId,
                armourItem.RootPartId,
                materialCategory,
                wearCaps);

            if (!result.Success)
                _itemStorage.RemoveItem(armourItem.ItemId);
        }
    }

    private string ResolveMaterialCategory(ItemInstance armourItem)
    {
        var rootPart = armourItem.Parts[armourItem.RootPartId];
        if (_defs.TryGetMaterial(rootPart.MaterialId, out var matDef))
        {
            return matDef.CategoryGroup switch
            {
                MaterialCategoryGroup.LightLayer => "Cloth",
                MaterialCategoryGroup.MediumLayer => "Leather",
                MaterialCategoryGroup.HeavyLayer => "Metal",
                _ => "Metal"
            };
        }
        return "Metal";
    }

    private Func<DefinitionId, double>? CreateDensityResolver()
    {
        return matId => _defs.TryGetMaterial(matId, out var mat)
            ? mat.BaseProps.Density
            : 1000.0;
    }

    private static float ComputeCollisionRadiusFromBody(List<BodyPartComponent> bodyParts, float fallback)
    {
        double maxTorsoWidth = 0.0;
        foreach (var part in bodyParts)
        {
            if (part.PartType == BodyPartType.Torso && part.Width > maxTorsoWidth)
                maxTorsoWidth = part.Width;
        }
        return maxTorsoWidth > 0.0 ? (float)(maxTorsoWidth / 2.0) : fallback;
    }
}
