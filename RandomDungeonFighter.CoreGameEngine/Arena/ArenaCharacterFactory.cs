using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items;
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
    private readonly ArmourCoverageBuilder _armourCoverageBuilder;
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
        _armourCoverageBuilder = new ArmourCoverageBuilder(defs);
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
        GenerateAndEquipCatalogWeapon(
            player,
            config.PlayerWeaponArchetype,
            config.PlayerWeaponMaterial);

        // Armour
        var playerArmour = config.PlayerArmour ?? ArenaArmourConfig.None;
        GenerateAndEquipLayeredArmour(
            player,
            playerArmour,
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

            var staminaMax = config.MonsterStaminaMax > 0 ? config.MonsterStaminaMax : spawnProfile.BaseStamina;
            var staminaRegenRate = spawnProfile.StaminaRegenPerSecond
                * (staminaMax / Math.Max(1.0, spawnProfile.BaseStamina));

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
                BaseDamage = (float)combatProfile.BaseDamage,
                VisionRange = combatProfile.VisionRange,
                VisionArcDegrees = combatProfile.VisionArcDegrees,
                BodyMaterialId = speciesDef.DefaultBodyMaterialId,
                HealthRegenPerSecond = config.MonsterHealthRegen,
                Strength = config.MonsterStrength,
                Dexterity = config.MonsterDexterity,
                Intelligence = 10.0,
                StaminaCurrent = staminaMax,
                StaminaMax = staminaMax,
                StaminaRegenPerSecond = staminaRegenRate,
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
                AttackCooldownDuration = combatProfile.AttackCooldown,
                AttackRange = combatProfile.AttackRange,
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

            // Override blood volume if specified
            if (config.MonsterMaxBloodVolume > 0.0)
            {
                monster.Blood = new BloodState
                {
                    TotalVolume = config.MonsterMaxBloodVolume,
                    CurrentVolume = config.MonsterMaxBloodVolume,
                    Type = monster.Blood.Type,
                    BloodColorPacked = monster.Blood.BloodColorPacked
                };
            }

            // Green blood for orcs
            if (config.MonsterSpeciesId.StartsWith("orc", StringComparison.OrdinalIgnoreCase))
                monster.Blood.BloodColorPacked = 0x00FF00FF;

            // Collision radius from body
            monster.CollisionRadius = ComputeCollisionRadiusFromBody(bodyParts, spawnProfile.CollisionRadius);

            monster.ResolveSurfaceHardness(_defs);

            // Weapon
            if (config.MonsterWeaponMode == ArenaWeaponMode.Specific)
            {
                GenerateAndEquipCatalogWeapon(
                    monster,
                    config.MonsterWeaponArchetype,
                    config.MonsterWeaponMaterial);
            }
            else
            {
                var weaponGen = new MonsterWeaponGenerator(_defs, _itemStorage, config.Seed + i + 2000);
                weaponGen.GenerateAndEquip(monster);
            }

            // Armour
            var monsterArmour = config.MonsterArmour ?? ArenaArmourConfig.None;
            GenerateAndEquipLayeredArmour(
                monster,
                monsterArmour,
                speciesDef,
                config.Seed + i + 3000);

            monsters.Add(monster);
        }

        return monsters;
    }

    // ── Private helpers ────────────────────────────────────────────────

    /// <summary>
    /// Builds a weapon from <see cref="DefaultWeaponCatalog"/> by archetype name
    /// and equips it on the creature's main hand.
    /// </summary>
    private void GenerateAndEquipCatalogWeapon(
        CreatureEntity creature,
        string archetypeDisplayName,
        string materialId)
    {
        var matId = new DefinitionId(materialId);
        if (!_defs.TryGetMaterial(matId, out _))
            matId = new DefinitionId("mat_iron");

        var weapon = DefaultWeaponCatalog.Build(archetypeDisplayName, _defs, creature.Id, matId);
        if (weapon is null)
            return;

        _itemStorage.StoreItem(weapon);
        creature.TryHoldItem(weapon.ItemId);
    }

    /// <summary>
    /// Mapping from <see cref="BodyPartType"/> to the armour part definition ID
    /// used when building armour items for that body slot.
    /// </summary>
    private static readonly (string ArmourDefId, BodyPartType BodyPart)[] ArmourSlotMap =
    {
        ("armour_chestplate", BodyPartType.Torso),
        ("armour_helmet", BodyPartType.Head),
        ("armour_pauldron", BodyPartType.UpperArm),
        ("armour_gauntlet", BodyPartType.LowerArm),
        ("armour_greave", BodyPartType.UpperLeg),
        ("armour_boot", BodyPartType.Foot),
    };

    /// <summary>
    /// Generates armour pieces from an <see cref="ArenaArmourConfig"/> and equips them.
    /// For each body part, layers are equipped innermost-first (Cloth, then Leather, then Metal).
    /// The <see cref="EquipService"/> enforces slot budget and layer ordering.
    /// </summary>
    private void GenerateAndEquipLayeredArmour(
        CreatureEntity creature,
        ArenaArmourConfig armourConfig,
        SpeciesDefinition speciesDef,
        int seed)
    {
        if (!armourConfig.HasAnyArmour)
            return;

        var rng = new Random(seed);
        var wearCaps = speciesDef.WearCapabilities;

        foreach (var (armourDefId, bodyPartType) in ArmourSlotMap)
        {
            var layers = armourConfig.GetLayersForPart(bodyPartType);
            if (layers.Count == 0)
                continue;

            var defId = new DefinitionId(armourDefId);
            if (!_defs.TryGetPart(defId, out var partDef))
                continue;

            // Find matching body part on the creature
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

            // Equip each enabled layer (innermost first)
            foreach (var (matId, layerLabel) in layers)
            {
                var matDefId = new DefinitionId(matId);
                if (!_defs.TryGetMaterial(matDefId, out _))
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
                armourItem.Name = $"{partDef.DisplayName} ({layerLabel})";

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
                else
                    _armourCoverageBuilder.BuildCoverage(armourItem, targetPart);
            }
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
