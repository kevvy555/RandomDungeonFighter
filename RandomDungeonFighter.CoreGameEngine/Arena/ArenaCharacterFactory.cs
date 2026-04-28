using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items;
using RandomDungeonFighter.CoreGameEngine.Items.Assembly;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Items.Generation;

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
        ArmourPartEquipBinding.ApplyStandardWearLayerResolver(_equipService);
        _armourCoverageBuilder = new ArmourCoverageBuilder(defs);
    }

    /// <summary>
    /// Creates a temporary player character from the arena config.
    /// Body parts, stats, weapon, and armour are all derived from config values.
    /// </summary>
    public Character CreatePlayer(ArenaConfig config, EntityId characterId)
    {
        var loadout = config.PlayerLoadout ?? new PlayerLoadoutBlueprint();
        return CreatePlayer(loadout, config.Seed, characterId);
    }

    /// <summary>
    /// Creates a player character from a neutral loadout blueprint (roster quick-create or arena temp fighter).
    /// </summary>
    public Character CreatePlayer(PlayerLoadoutBlueprint loadout, int seed, EntityId characterId)
    {
        var speciesDef = _speciesStore.GetSpecies(loadout.SpeciesId);
        var rng = new Random(seed);

        var player = new Character
        {
            Id = characterId,
            SpeciesId = loadout.SpeciesId,
            Name = "Arena Fighter",
            Kind = CharacterKind.Player,
            BodyMaterialId = speciesDef.DefaultBodyMaterialId,

            Strength = loadout.Strength,
            Dexterity = loadout.Dexterity,
            StaminaCurrent = loadout.StaminaMax,
            StaminaMax = loadout.StaminaMax,
        };

        var bodySeed = rng.Next();
        Func<DefinitionId, double>? densityResolver = CreateDensityResolver();
        var bodyParts = _bodyGenerator.Generate(speciesDef, bodySeed, densityResolver);
        player.SetBodyParts(bodyParts);
        player.InitialiseHandSlots(speciesDef.HandCount);

        if (loadout.MaxBloodVolume > 0.0)
        {
            player.Blood = new BloodState
            {
                TotalVolume = loadout.MaxBloodVolume,
                CurrentVolume = loadout.MaxBloodVolume,
                Type = player.Blood.Type,
                BloodColorPacked = player.Blood.BloodColorPacked
            };
        }

        player.ResolveSurfaceHardness(_defs);

        GenerateAndEquipCatalogWeapon(
            player,
            loadout.WeaponArchetypeDisplayName,
            loadout.WeaponMaterialId);

        var playerArmour = loadout.Armour ?? ArenaArmourConfig.None;
        GenerateAndEquipLayeredArmour(
            player,
            playerArmour,
            speciesDef,
            seed);

        return player;
    }

    /// <summary>
    /// Replaces a persisted roster character's held/worn equipment and core combat stats with
    /// <see cref="ArenaConfig.PlayerLoadout"/> for an arena session (mirrors <see cref="CreatePlayer(ArenaConfig, EntityId)"/>).
    /// </summary>
    public void ApplyRosterPlayerArenaLoadout(Character player, ArenaConfig config)
    {
        ArgumentNullException.ThrowIfNull(player);
        ArgumentNullException.ThrowIfNull(config);

        var loadout = config.PlayerLoadout ?? new PlayerLoadoutBlueprint();
        var speciesDef = _speciesStore.GetSpecies(player.SpeciesId);

        StripCreatureLoadoutForArenaReplace(player);

        player.Strength = loadout.Strength;
        player.Dexterity = loadout.Dexterity;
        if (loadout.StaminaMax > 0.0)
        {
            player.StaminaMax = loadout.StaminaMax;
            player.StaminaCurrent = loadout.StaminaMax;
        }

        if (loadout.MaxBloodVolume > 0.0)
        {
            player.Blood = new BloodState
            {
                TotalVolume = loadout.MaxBloodVolume,
                CurrentVolume = loadout.MaxBloodVolume,
                Type = player.Blood.Type,
                BloodColorPacked = player.Blood.BloodColorPacked
            };
        }

        player.ResolveSurfaceHardness(_defs);

        GenerateAndEquipCatalogWeapon(
            player,
            loadout.WeaponArchetypeDisplayName,
            loadout.WeaponMaterialId);

        var playerArmour = loadout.Armour ?? ArenaArmourConfig.None;
        GenerateAndEquipLayeredArmour(
            player,
            playerArmour,
            speciesDef,
            config.Seed);
    }

    /// <summary>
    /// Removes all worn and held items from the creature for an arena loadout swap.
    /// Strips those item IDs from <see cref="CreatureEntity.OwnedItemIds"/> so they do not appear
    /// as a duplicate unequipped set next to newly generated arena gear, while keeping the
    /// <see cref="ItemInstance"/> rows in <see cref="ItemStorageService"/> (clearing
    /// <see cref="ItemInstance.OwnerCharacterId"/>) so a pre-fight roster snapshot can restore
    /// them after the match.
    /// </summary>
    private void StripCreatureLoadoutForArenaReplace(CreatureEntity creature)
    {
        var replacedItemIds = new HashSet<EntityId>();

        foreach (var bp in creature.BodyParts)
        {
            foreach (var w in bp.WornItems)
                replacedItemIds.Add(w.ItemId);
        }

        foreach (var bp in creature.BodyParts)
        {
            if (bp.PartType == BodyPartType.Hand && bp.HeldItemId is { } heldId)
                replacedItemIds.Add(heldId);
        }

        foreach (var bp in creature.BodyParts)
        {
            var worn = bp.WornItems.ToList();
            foreach (var w in worn)
                _equipService.ForceUnequip(bp, w.ItemId);
        }

        foreach (var bp in creature.BodyParts)
        {
            if (bp.PartType == BodyPartType.Hand && bp.HeldItemId is { } heldId)
                creature.TryReleaseItem(heldId);
        }

        foreach (var itemId in replacedItemIds)
        {
            creature.RemoveOwnedItem(itemId);
            if (_itemStorage.GetItem(itemId) is { } item)
                item.OwnerCharacterId = null;
        }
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

            // Dark olive-green blood for orcs
            if (config.MonsterSpeciesId.StartsWith("orc", StringComparison.OrdinalIgnoreCase))
                monster.Blood.BloodColorPacked = 0x2D5A1EFF;

            TorsoCollisionBounds.ApplyToEntityFromBodyParts(monster, bodyParts, spawnProfile.CollisionRadius);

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
                var weaponParts = WeaponPartCandidates.FromDefinitionStore(_defs);
                var weaponProfile = new WeaponGenerationProfile(
                    weaponParts.StructuralWeaponFrames,
                    weaponParts.FinishingWeaponStriking,
                    WeaponMaterialCandidates.FromDefinitionStore(_defs));
                var itemGen = new ItemGenerator(_defs, config.Seed + i + 2000);
                var weapons = itemGen.Generate(monster.Id, weaponProfile);
                var equipService = new CreatureEquipmentService(_itemStorage, new WeaponEquipStrategy());
                equipService.EquipGeneratedItems(monster, weapons);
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
        creature.AddOwnedItem(weapon.ItemId);
        creature.TryHoldItem(weapon.ItemId);
    }

    /// <summary>
    /// Body slots processed for layered arena armour (order matches previous slot coverage; includes shoulder).
    /// Part definition per layer comes from <see cref="ArmourPartEquipBinding.ResolveArmourPartDefinitionId"/>.
    /// </summary>
    private static readonly BodyPartType[] ArenaArmourBodyPartTargets =
    {
        BodyPartType.Torso,
        BodyPartType.Head,
        BodyPartType.UpperArm,
        BodyPartType.LowerArm,
        BodyPartType.Hand,
        BodyPartType.Finger,
        BodyPartType.UpperLeg,
        BodyPartType.LowerLeg,
        BodyPartType.Foot,
        BodyPartType.Shoulder,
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
        var densityResolver = CreateDensityResolver();
        var partOrdinals = new Dictionary<(BodyPartType PartType, int SideIndex), int>();

        foreach (var bodyPartType in ArenaArmourBodyPartTargets)
        {
            // All external instances of this slot (e.g. left + right UpperArm), not just the first in the flat list.
            var targetParts = creature.BodyParts
                .Where(bp => bp.PartType == bodyPartType && !bp.IsSevered && bp.ParentBodyPartId is null)
                .ToList();

            if (targetParts.Count == 0)
                continue;

            foreach (var targetPart in targetParts)
            {
                var sideOrdinal = IncrementSlotOrdinal(partOrdinals, bodyPartType, targetPart.SideIndex);
                var layers = armourConfig.GetLayersForPart(bodyPartType, targetPart.SideIndex);
                if (layers.Count == 0)
                    continue;

                // Equip each enabled layer (innermost first) on this body instance
                foreach (var (matId, layerLabel) in layers)
                {
                    var matDefId = new DefinitionId(matId);
                    if (!_defs.TryGetMaterial(matDefId, out _))
                        continue;

                    var defId = ArmourPartEquipBinding.ResolveArmourPartDefinitionId(bodyPartType, layerLabel);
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
                        depth: partDef.DefaultDepth,
                        densityResolver: densityResolver);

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
                    var sideLabel = targetPart.SideIndex == 0 ? "Left" : "Right";
                    var ordinalSuffix = sideOrdinal > 1 ? $" #{sideOrdinal}" : string.Empty;
                    armourItem.Name = $"{partDef.DisplayName} {bodyPartType} ({sideLabel}{ordinalSuffix}, {layerLabel})";

                    _itemStorage.StoreItem(armourItem);
                    creature.AddOwnedItem(armourItem.ItemId);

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
    }

    private static int IncrementSlotOrdinal(
        Dictionary<(BodyPartType PartType, int SideIndex), int> ordinals,
        BodyPartType partType,
        int sideIndex)
    {
        var key = (partType, sideIndex);
        if (!ordinals.TryGetValue(key, out var current))
            current = 0;

        current++;
        ordinals[key] = current;
        return current;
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

}
