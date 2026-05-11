using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Arena;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Items;
using RandomDungeonFighter.CoreGameEngine.Items.Assembly;
using RandomDungeonFighter.CoreGameEngine.Items.Utilities;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Assembly;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Generation;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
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
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

namespace RandomDungeonFighter.CoreGameEngine.Creatures;

/// <summary>
/// Builds <see cref="Character"/> and <see cref="MonsterInstance"/> instances from
/// <see cref="CreatureBlueprint"/>, including procedural body generation and optional equipment.
/// </summary>
public sealed class CreatureFactory
{
    private readonly SpeciesDefinitionStore _speciesStore;
    private readonly IDefinitionStore _defs;
    private readonly ItemStorageService? _itemStorage;
    private readonly EquipService? _equipService;
    private readonly int _proceduralItemSeed;
    private readonly SpeciesBodyGenerator _bodyGenerator = new();

    public CreatureFactory(
        SpeciesDefinitionStore speciesStore,
        IDefinitionStore defs,
        ItemStorageService? itemStorage,
        EquipService? equipService,
        int proceduralItemSeed)
    {
        _speciesStore = speciesStore ?? throw new ArgumentNullException(nameof(speciesStore));
        _defs = defs ?? throw new ArgumentNullException(nameof(defs));
        _itemStorage = itemStorage;
        _equipService = equipService;
        _proceduralItemSeed = proceduralItemSeed;
    }

    private bool HasItemKit => _itemStorage is not null;

    /// <summary>
    /// Merges <see cref="ArenaConfig.PlayerLoadout"/> with arena defaults and normalizes armour mode.
    /// </summary>
    public static CreatureBlueprint BuildArenaPlayerBlueprint(ArenaConfig config)
    {
        var player = config.PlayerLoadout ?? new CreatureBlueprint(
            Kind: CharacterKind.Player,
            SpeciesId: "human",
            WeaponMode: CreatureWeaponEquipmentMode.Catalog,
            WeaponArchetypeDisplayName: "Short Sword",
            WeaponMaterialId: "mat_iron");

        var speciesId = string.IsNullOrWhiteSpace(player.SpeciesId) ? "human" : player.SpeciesId;
        var armourMode = player.ArenaArmour?.HasAnyArmour == true
            ? CreatureArmourEquipmentMode.ArenaLayered
            : CreatureArmourEquipmentMode.None;

        return player with
        {
            Kind = CharacterKind.Player,
            SpeciesId = speciesId,
            ArmourMode = armourMode,
            ArenaArmourSeed = player.ArenaArmourSeed != 0 ? player.ArenaArmourSeed : config.Seed,
        };
    }

    public Character CreatePlayer(CreatureBlueprint blueprint, EntityId id, int seed)
    {
        ArgumentNullException.ThrowIfNull(blueprint);
        if (blueprint.Kind != CharacterKind.Player)
            throw new ArgumentException("Blueprint Kind must be Player.", nameof(blueprint));

        var speciesDef = _speciesStore.GetSpecies(blueprint.SpeciesId);
        var combat = _speciesStore.GetCombatProfile(blueprint.SpeciesId);
        var spawn = _speciesStore.GetSpawnProfile(blueprint.SpeciesId);

        var rng = new Random(seed ^ id.GetHashCode());
        var character = new Character
        {
            Id = id,
            Kind = CharacterKind.Player,
            SpeciesId = blueprint.SpeciesId,
            Strength = blueprint.Strength,
            Dexterity = blueprint.Dexterity,
            Intelligence = blueprint.Intelligence,
            HealthRegenPerSecond = blueprint.HealthRegenPerSecond,
            FacingAngle = blueprint.FacingAngle,
            VisionRange = combat.VisionRange,
            VisionArcDegrees = combat.VisionArcDegrees,
            CollisionRadius = spawn.CollisionRadius,
            X = blueprint.X,
            Y = blueprint.Y,
            Z = blueprint.DepthLevel,
        };

        character.Name = ResolvePlayerDisplayName(blueprint);

        var bodySeed = rng.Next() ^ blueprint.WeaponProceduralSeedOffset;
        GenerateBody(character, speciesDef, bodySeed);

        ApplyBloodVolumeOverride(character, blueprint);

        var staminaMax = blueprint.StaminaMax > 0 ? blueprint.StaminaMax : spawn.BaseStamina;
        character.StaminaMax = staminaMax;
        character.StaminaCurrent = staminaMax;
        character.StaminaRegenPerSecond = spawn.StaminaRegenPerSecond * blueprint.StaminaRegenScale;

        ApplyPlayerEquipment(character, blueprint, speciesDef, rng);

        return character;
    }

    public MonsterInstance CreateMonster(CreatureBlueprint blueprint, Random rng, HashSet<string> usedMonsterNames)
    {
        ArgumentNullException.ThrowIfNull(blueprint);
        if (blueprint.Kind != CharacterKind.Monster)
            throw new ArgumentException("Blueprint Kind must be Monster.", nameof(blueprint));

        var speciesDef = _speciesStore.GetSpecies(blueprint.SpeciesId);
        var combat = _speciesStore.GetCombatProfile(blueprint.SpeciesId);
        var spawn = _speciesStore.GetSpawnProfile(blueprint.SpeciesId);

        var monster = new MonsterInstance
        {
            Id = EntityId.New(),
            SpeciesId = blueprint.SpeciesId,
            Strength = blueprint.Strength,
            Dexterity = blueprint.Dexterity,
            Intelligence = blueprint.Intelligence,
            BaseDamage = (float)combat.BaseDamage,
            FacingAngle = blueprint.FacingAngle,
            HealthRegenPerSecond = blueprint.HealthRegenPerSecond,
            MonsterTier = blueprint.MonsterTier,
            SpeedTilesPerSecond = blueprint.SpeedTilesPerSecond,
            AttackCooldownDuration = combat.AttackCooldown,
            AttackRange = combat.AttackRange,
            SpritePrefix = spawn.SpritePrefix,
            DeadSpritePath = spawn.DeadSpritePath,
            LootMaterialId = combat.LootMaterialId,
            LootCount = combat.LootCount,
            CollisionRadius = spawn.CollisionRadius,
            DepthLevel = blueprint.DepthLevel,
            DungeonIndex = blueprint.DungeonIndex,
            State = blueprint.InitialMonsterState,
            Behavior = blueprint.InitialBehavior,
            Tier = blueprint.InitialTier,
            EverActivated = blueprint.EverActivated,
            IsCorridorSpawn = blueprint.IsCorridorSpawn,
            OriginRoomCenterX = blueprint.OriginRoomCenterX,
            OriginRoomCenterY = blueprint.OriginRoomCenterY,
            OriginRoomRadius = blueprint.OriginRoomRadius,
            VisionRange = combat.VisionRange,
            VisionArcDegrees = combat.VisionArcDegrees,
        };

        monster.Position = new SpatialCoordinate(
            SegmentAddress.Origin,
            new LocalPosition(blueprint.X, blueprint.Y, blueprint.DepthLevel));

        monster.Name = ResolveMonsterName(blueprint, rng, usedMonsterNames);

        var bodySeed = rng.Next() ^ blueprint.WeaponProceduralSeedOffset;
        GenerateBody(monster, speciesDef, bodySeed);

        ApplyBloodVolumeOverride(monster, blueprint);

        var staminaMax = blueprint.StaminaMax > 0 ? blueprint.StaminaMax : spawn.BaseStamina;
        monster.StaminaMax = staminaMax;
        monster.StaminaCurrent = staminaMax;
        monster.StaminaRegenPerSecond = spawn.StaminaRegenPerSecond * blueprint.StaminaRegenScale;

        ApplyMonsterEquipment(monster, blueprint, speciesDef, rng);

        return monster;
    }

    public List<MonsterInstance> CreateArenaMonsters(ArenaConfig config, float centerX, float centerY, float roomRadius)
    {
        var list = new List<MonsterInstance>();
        var rng = new Random(config.Seed);
        var usedNames = new HashSet<string>(StringComparer.Ordinal);

        for (var i = 0; i < config.MonsterCount; i++)
        {
            var ox = roomRadius > 0 ? (float)(rng.NextDouble() - 0.5) * 2f * roomRadius * 0.85f : 0f;
            var oy = roomRadius > 0 ? (float)(rng.NextDouble() - 0.5) * 2f * roomRadius * 0.85f : 0f;

            var weaponMode = config.MonsterWeaponMode == ArenaWeaponMode.Specific
                ? CreatureWeaponEquipmentMode.Catalog
                : CreatureWeaponEquipmentMode.Procedural;

            var armourMode = config.MonsterArmour?.HasAnyArmour == true
                ? CreatureArmourEquipmentMode.ArenaLayered
                : CreatureArmourEquipmentMode.None;

            var bp = new CreatureBlueprint(
                Kind: CharacterKind.Monster,
                SpeciesId: config.MonsterSpeciesId,
                NameMode: CreatureNameMode.UniqueMonsterOrc,
                Strength: config.MonsterStrength,
                Dexterity: config.MonsterDexterity,
                Intelligence: 10.0,
                StaminaMax: config.MonsterStaminaMax,
                StaminaRegenScale: 1.0,
                MaxBloodVolumeOverride: config.MonsterMaxBloodVolume,
                MonsterTier: config.MonsterTier,
                SpeedTilesPerSecond: config.MonsterSpeed,
                HealthRegenPerSecond: 0f,
                X: centerX + ox,
                Y: centerY + oy,
                DepthLevel: 0,
                DungeonIndex: 0,
                FacingAngle: (float)(rng.NextDouble() * Math.PI * 2),
                WeaponMode: weaponMode,
                WeaponArchetypeDisplayName: config.MonsterWeaponArchetype,
                WeaponMaterialId: config.MonsterWeaponMaterial,
                WeaponProceduralSeedOffset: rng.Next(),
                ArmourMode: armourMode,
                ArenaArmour: config.MonsterArmour,
                ArenaArmourSeed: unchecked(config.Seed + i * 7919),
                ProceduralContainers: false,
                ApplyDungeonProceduralKit: false,
                InitialTier: SimulationTier.Full,
                EverActivated: true);

            list.Add(CreateMonster(bp, rng, usedNames));
        }

        return list;
    }

    /// <summary>
    /// Replaces arena weapon and armour on a roster character using the current <see cref="ArenaConfig"/>.
    /// </summary>
    public void ApplyRosterPlayerArenaLoadout(Character character, ArenaConfig config)
    {
        ArgumentNullException.ThrowIfNull(character);
        if (!HasItemKit)
            return;

        StripArenaReplaceableGear(character);

        var bp = BuildArenaPlayerBlueprint(config);
        var speciesDef = _speciesStore.GetSpecies(bp.SpeciesId);
        var rng = new Random(config.Seed ^ character.Id.GetHashCode());

        ApplyCatalogWeapon(character, bp);
        ApplyArenaLayeredArmourDirect(character, bp, speciesDef, rng);
    }

    private void StripArenaReplaceableGear(Character character)
    {
        if (_equipService is null)
            return;
        foreach (var part in character.BodyParts)
        {
            var worn = part.WornItems.ToList();
            foreach (var w in worn)
                _equipService.ForceUnequip(part, w.ItemId);
        }

        var mainHand = character.MainHandItemId;

        if (mainHand is not null)
            character.TryReleaseItem(mainHand.Value);

        foreach (var oid in character.OwnedItemIds.ToArray())
        {
            var item = _itemStorage!.GetItem(oid);
            if (item is null)
            {
                character.RemoveOwnedItem(oid);
                continue;
            }

            var remove = item.IsWearable
                         || (mainHand is not null && oid == mainHand.Value);
            if (!remove)
                continue;

            character.RemoveOwnedItem(oid);
            _itemStorage.RemoveItem(oid);
        }
    }

    private void ApplyPlayerEquipment(
        Character character,
        CreatureBlueprint blueprint,
        SpeciesDefinition speciesDef,
        Random rng)
    {
        if (blueprint.ApplyDungeonProceduralKit)
            return;

        ApplyCatalogWeapon(character, blueprint);
        ApplyArenaLayeredArmourDirect(character, blueprint, speciesDef, rng);
    }

    private void ApplyMonsterEquipment(
        MonsterInstance monster,
        CreatureBlueprint blueprint,
        SpeciesDefinition speciesDef,
        Random rng)
    {
        if (blueprint.ApplyDungeonProceduralKit)
        {
            ApplyDungeonProceduralKit(monster, blueprint, speciesDef, rng);
            return;
        }

        ApplyMonsterWeapon(monster, blueprint, speciesDef, rng);

        if (blueprint.ArmourMode == CreatureArmourEquipmentMode.ArenaLayered)
            ApplyArenaLayeredArmourDirect(monster, blueprint, speciesDef, rng);
    }

    private void ApplyMonsterWeapon(
        MonsterInstance monster,
        CreatureBlueprint blueprint,
        SpeciesDefinition speciesDef,
        Random rng)
    {
        if (!HasItemKit)
            return;

        switch (blueprint.WeaponMode)
        {
            case CreatureWeaponEquipmentMode.Catalog:
            {
                var mat = new DefinitionId(blueprint.WeaponMaterialId);
                var weapon = DefaultWeaponCatalog.Build(blueprint.WeaponArchetypeDisplayName, _defs, monster.Id, mat);
                if (weapon is null)
                    return;
                _itemStorage!.StoreItem(weapon);
                monster.AddOwnedItem(weapon.ItemId);
                monster.TryHoldItem(weapon.ItemId);
                return;
            }
            case CreatureWeaponEquipmentMode.Procedural:
            {
                if (_equipService is null)
                    return;
                ArmourPartEquipBinding.ApplyStandardWearLayerResolver(_equipService);
                var weaponStrategy = new WeaponEquipStrategy();
                var equipKit = new CreatureEquipmentService(_itemStorage!, weaponStrategy);
                var itemRng = new Random(rng.Next() ^ blueprint.WeaponProceduralSeedOffset);
                var generator = new ItemGenerator(_defs, itemRng);
                var parts = WeaponPartCandidates.FromDefinitionStore(_defs);
                var mats = WeaponMaterialCandidates.FromDefinitionStore(_defs);
                if (parts.StructuralWeaponFrames.Count == 0 || mats.Count == 0)
                    return;
                var profile = new WeaponGenerationProfile(
                    parts.StructuralWeaponFrames,
                    parts.FinishingWeaponStriking,
                    mats);
                var weapons = generator.Generate(monster.Id, profile);
                equipKit.EquipGeneratedItems(monster, weapons, speciesDef);
                return;
            }
            default:
                return;
        }
    }

    private void ApplyCatalogWeapon(Character character, CreatureBlueprint blueprint)
    {
        if (!HasItemKit || blueprint.WeaponMode != CreatureWeaponEquipmentMode.Catalog)
            return;

        var mat = new DefinitionId(blueprint.WeaponMaterialId);
        var weapon = DefaultWeaponCatalog.Build(blueprint.WeaponArchetypeDisplayName, _defs, character.Id, mat)
                     ?? DefaultWeaponCatalog.BuildDefault(_defs, character.Id);
        if (weapon is null)
            return;

        _itemStorage!.StoreItem(weapon);
        character.AddOwnedItem(weapon.ItemId);
        character.TryHoldItem(weapon.ItemId);
    }

    private void ApplyDungeonProceduralKit(
        MonsterInstance monster,
        CreatureBlueprint blueprint,
        SpeciesDefinition speciesDef,
        Random rng)
    {
        if (!HasItemKit)
            return;
        if (_equipService is null)
            return;

        ArmourPartEquipBinding.ApplyStandardWearLayerResolver(_equipService);
        var weaponStrat = new WeaponEquipStrategy();
        var armourStrat = new ArmourEquipStrategy(_defs, _equipService);
        var containerStrat = new ContainerEquipStrategy();
        var kit = new CreatureEquipmentService(_itemStorage!, weaponStrat, armourStrat, containerStrat);

        var parts = WeaponPartCandidates.FromDefinitionStore(_defs);
        var wmats = WeaponMaterialCandidates.FromDefinitionStore(_defs);
        if (parts.StructuralWeaponFrames.Count > 0 && wmats.Count > 0)
        {
            var weaponRng = new Random(rng.Next() ^ blueprint.WeaponProceduralSeedOffset);
            var wGen = new ItemGenerator(_defs, weaponRng);
            var weapons = wGen.Generate(monster.Id, new WeaponGenerationProfile(
                parts.StructuralWeaponFrames,
                parts.FinishingWeaponStriking,
                wmats));
            kit.EquipGeneratedItems(monster, weapons, speciesDef);
        }

        var armourGen = new ItemGenerator(_defs, new Random(rng.Next()));
        var armourItems = armourGen.Generate(monster.Id, new ArmourGenerationProfile { SlotChance = 0.5 });
        kit.EquipGeneratedItems(monster, armourItems, speciesDef);

        if (!blueprint.ProceduralContainers)
            return;

        var cParts = ContainerPartCandidates.FromDefinitionStore(_defs);
        var cMats = ContainerMaterialCandidates.FromDefinitionStore(_defs);
        if (cParts.Count == 0 || cMats.Count == 0)
            return;

        var cGen = new ItemGenerator(_defs, new Random(rng.Next()));
        var containers = cGen.Generate(monster.Id, new ContainerGenerationProfile(cParts, cMats));
        kit.EquipGeneratedItems(monster, containers, speciesDef);
    }

    private void ApplyArenaLayeredArmourDirect(
        CreatureEntity creature,
        CreatureBlueprint blueprint,
        SpeciesDefinition speciesDef,
        Random rng)
    {
        if (!HasItemKit || blueprint.ArmourMode != CreatureArmourEquipmentMode.ArenaLayered || blueprint.ArenaArmour is null)
            return;
        if (_equipService is null)
            return;

        ArmourPartEquipBinding.ApplyStandardWearLayerResolver(_equipService);
        var coverageBuilder = new ArmourCoverageBuilder(_defs);
        var generator = new ItemGenerator(_defs, new Random(rng.Next() ^ blueprint.ArenaArmourSeed));

        foreach (var part in creature.BodyParts)
        {
            if (part.ParentBodyPartId is not null)
                continue;

            var layers = blueprint.ArenaArmour.GetLayersForPart(part.PartType, part.SideIndex);
            foreach (var (materialIdStr, layerLabel) in layers)
            {
                var defId = ArmourPartEquipBinding.ResolveArmourPartDefinitionId(part.PartType, layerLabel);
                if (!_defs.TryGetPart(defId, out _))
                    continue;

                var materialId = new DefinitionId(materialIdStr);
                if (!_defs.TryGetMaterial(materialId, out _))
                    continue;

                var mq = 50 + rng.Next(51);
                var req = new ItemGenerationRequest
                {
                    AssemblyMode = ItemAssemblyMode.SinglePart,
                    RootPartDefinitionId = defId,
                    MaterialId = materialId,
                    MQ = mq,
                    AQ = 50,
                    TargetBodyPartType = part.PartType,
                    MaterialCategory = layerLabel,
                    IsWearable = true,
                };

                var built = generator.Generate(creature.Id, new FixedRequestsProfile(req));
                if (built.Count == 0)
                    continue;

                var item = built[0].Item;
                _itemStorage!.StoreItem(item);
                creature.AddOwnedItem(item.ItemId);

                var result = _equipService.Equip(
                    part,
                    item.ItemId,
                    item.RootPartId,
                    layerLabel,
                    speciesDef.WearCapabilities);

                if (!result.Success)
                {
                    creature.RemoveOwnedItem(item.ItemId);
                    _itemStorage.RemoveItem(item.ItemId);
                    continue;
                }

                coverageBuilder.BuildCoverage(item, part);
            }
        }
    }

    private void GenerateBody(CreatureEntity creature, SpeciesDefinition speciesDef, int bodySeed)
    {
        Func<DefinitionId, double>? densityResolver = matId =>
            _defs.TryGetMaterial(matId, out var mat) ? mat.BaseProps.Density : 1000.0;

        var bodyParts = _bodyGenerator.Generate(speciesDef, bodySeed, densityResolver);
        creature.SetBodyParts(bodyParts);
        creature.AttachBodyPartDensityResolvers(densityResolver);
        creature.InitialiseHandSlots(speciesDef.HandCount);
    }

    private static void ApplyBloodVolumeOverride(CreatureEntity creature, CreatureBlueprint blueprint)
    {
        if (blueprint.MaxBloodVolumeOverride <= 0.0)
            return;

        creature.Blood.TotalVolume = blueprint.MaxBloodVolumeOverride;
        creature.Blood.CurrentVolume = blueprint.MaxBloodVolumeOverride;
    }

    private static string ResolvePlayerDisplayName(CreatureBlueprint blueprint) =>
        blueprint.NameMode switch
        {
            CreatureNameMode.Fixed => string.IsNullOrWhiteSpace(blueprint.FixedName)
                ? blueprint.PlayerDisplayName
                : blueprint.FixedName!,
            CreatureNameMode.DisplayNameIndexed =>
                $"{blueprint.PlayerDisplayName} {blueprint.NameIndex}",
            _ => blueprint.PlayerDisplayName,
        };

    private static string ResolveMonsterName(CreatureBlueprint blueprint, Random rng, HashSet<string> usedMonsterNames)
    {
        switch (blueprint.NameMode)
        {
            case CreatureNameMode.Fixed when !string.IsNullOrWhiteSpace(blueprint.FixedName):
                return blueprint.FixedName!;
            case CreatureNameMode.DisplayNameIndexed:
                return $"{blueprint.PlayerDisplayName} {blueprint.NameIndex}";
            default:
                return OrcNameGenerator.GenerateMonsterName(rng, usedMonsterNames);
        }
    }

    private sealed class FixedRequestsProfile : IItemGenerationProfile
    {
        private readonly IReadOnlyList<ItemGenerationRequest> _requests;

        public FixedRequestsProfile(ItemGenerationRequest request)
        {
            _requests = [request];
        }

        public IReadOnlyList<ItemGenerationRequest> CreateRequests(Random rng, IDefinitionStore defs) => _requests;
    }
}
