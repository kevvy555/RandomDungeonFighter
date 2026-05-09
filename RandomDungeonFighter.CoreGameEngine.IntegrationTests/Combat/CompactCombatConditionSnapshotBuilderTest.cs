using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Combat.Injuries;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Enums;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Combat;

[TestFixture]
public sealed class CompactCombatConditionSnapshotBuilderTest
{
    [Test]
    public void Build_OrdersExternalPartsAndAssignsInstanceOrdinals_Deterministically()
    {
        var head = Part(BodyPartType.Head, sideIndex: 0, guid: "10000000-0000-0000-0000-000000000001");
        var rightArm = Part(BodyPartType.UpperArm, sideIndex: 1, guid: "20000000-0000-0000-0000-000000000001");
        var leftArm = Part(BodyPartType.UpperArm, sideIndex: 0, guid: "20000000-0000-0000-0000-000000000002");
        var fingerA = Part(BodyPartType.Finger, sideIndex: 0, guid: "30000000-0000-0000-0000-000000000002");
        var fingerB = Part(BodyPartType.Finger, sideIndex: 0, guid: "30000000-0000-0000-0000-000000000001");
        var heart = Part(BodyPartType.Heart, sideIndex: 0, guid: "40000000-0000-0000-0000-000000000001");
        heart.ParentBodyPartId = head.ComponentId.Value;
        heart.OrganType = "Heart";
        heart.OrganHealth = 1f;
        head.ChildOrganIds.Add(heart.ComponentId.Value);

        var creature = new CreatureEntity { SpeciesId = InitialSpeciesData.Human.Id };
        creature.SetBodyParts(new[] { rightArm, heart, fingerA, head, leftArm, fingerB });

        var builder = new CompactCombatConditionSnapshotBuilder();
        var snapshot = builder.Build(creature, recentHit: null, speciesDefinition: InitialSpeciesData.Human.Definition);

        var ordered = snapshot.BodyPartStates.Select(s => (s.PartType, s.SideIndex, s.InstanceOrdinalWithinType)).ToList();
        Assert.That(ordered, Is.EqualTo(new List<(BodyPartType, int, int)>
        {
            (BodyPartType.Head, 0, 0),
            (BodyPartType.UpperArm, 0, 0),
            (BodyPartType.UpperArm, 1, 0),
            (BodyPartType.Finger, 0, 0),
            (BodyPartType.Finger, 0, 1)
        }));
        Assert.That(snapshot.BodyPartStates.Count, Is.EqualTo(5), "Internal organs must not be listed as external body entries.");
        Assert.That(snapshot.BodyPartStates[1].DisplayName, Is.EqualTo("Left UpperArm"));
        Assert.That(snapshot.BodyPartStates[2].DisplayName, Is.EqualTo("Right UpperArm"));
    }

    [Test]
    public void Build_RecentHitClassification_BlockedUsesBodyPartIdMapping()
    {
        var arm = Part(BodyPartType.UpperArm, sideIndex: 0, guid: "50000000-0000-0000-0000-000000000001");
        var creature = new CreatureEntity { SpeciesId = InitialSpeciesData.Human.Id };
        creature.SetBodyParts(new[] { arm });

        var recentHit = new CombatHitOutcome
        {
            StrikeLanded = true,
            DamageAfterArmour = 0.0,
            WoundSeverityResult = WoundSeverity.None,
            HitBodyPart = new HitBodyPartSnapshot
            {
                PartType = arm.PartType,
                ComponentId = arm.ComponentId
            }
        };

        var builder = new CompactCombatConditionSnapshotBuilder();
        var snapshot = builder.Build(creature, recentHit, InitialSpeciesData.Human.Definition);

        Assert.Multiple(() =>
        {
            Assert.That(snapshot.RecentHit.HasRecentHit, Is.True);
            Assert.That(snapshot.RecentHit.LastHitResult, Is.EqualTo(CompactRecentHitResult.Blocked));
            Assert.That(snapshot.RecentHit.LastHitBodyPartId, Is.EqualTo(arm.ComponentId));
            Assert.That(snapshot.RecentHit.LastHitBodyPart, Is.EqualTo("UpperArm"));
            Assert.That(snapshot.BodyPartStates.Single().WasRecentlyHit, Is.True);
        });
    }

    [Test]
    public void Build_InternalWarningsAndActiveEffects_AreProjectedFromCoreState()
    {
        var torso = Part(BodyPartType.Torso, sideIndex: 0, guid: "60000000-0000-0000-0000-000000000001");
        var leg = Part(BodyPartType.UpperLeg, sideIndex: 0, guid: "60000000-0000-0000-0000-000000000002");
        leg.CutCount = 1;

        var heart = Part(BodyPartType.Heart, sideIndex: 0, guid: "60000000-0000-0000-0000-000000000003");
        heart.ParentBodyPartId = torso.ComponentId.Value;
        heart.OrganType = "Heart";
        heart.OrganHealth = 0f;
        torso.ChildOrganIds.Add(heart.ComponentId.Value);

        var creature = new CreatureEntity { SpeciesId = InitialSpeciesData.Human.Id };
        creature.SetBodyParts(new[] { torso, leg, heart });
        creature.Blood = new BloodState
        {
            TotalVolume = 5.0,
            CurrentVolume = 0.0,
            Type = BloodType.Normal
        };
        creature.DeathState = new DeathState
        {
            ActiveTimers = new List<DeathTimer>
            {
                new()
                {
                    OrganType = "Heart",
                    Cause = "Heart failure",
                    RemainingGameSeconds = 12.0
                }
            }
        };

        var defService = new InjuryEffectDefinitionService();
        defService.Register(new InjuryEffectDefinition
        {
            SpeciesId = InitialSpeciesData.Human.Id,
            Effects = new List<BodyPartInjuryEffect>
            {
                new()
                {
                    PartType = BodyPartType.UpperLeg,
                    MinSeverity = WoundSeverity.Cut,
                    AffectedStat = "Speed",
                    Multiplier = 0.5,
                    SpecialEffect = "CannotWalk",
                    Cumulative = false
                }
            }
        });

        var builder = new CompactCombatConditionSnapshotBuilder(
            injuryEffectService: new InjuryEffectService(),
            injuryDefService: defService);

        var snapshot = builder.Build(creature, recentHit: null, speciesDefinition: InitialSpeciesData.Human.Definition);

        Assert.That(snapshot.InternalWarnings.Any(w => w.Label.Contains("Heart", StringComparison.Ordinal)), Is.True);
        Assert.That(snapshot.InternalWarnings.Any(w => w.Countdown == "12.0s"), Is.True);
        Assert.That(snapshot.ActivePenalties.Any(p => p.StartsWith("Speed Reduced", StringComparison.Ordinal)), Is.True);
        Assert.That(snapshot.ActivePenalties.Contains("Heavy Bleeding"), Is.True);
        Assert.That(snapshot.ActivePenalties.Contains("Fatal Blood Loss"), Is.True);
        Assert.That(snapshot.ActiveSpecialEffects.Contains("CannotWalk"), Is.True);
    }

    [Test]
    public void Build_ArmourDurability_FallsBackWhenWornItemPartIdDoesNotMatchCoverageRow()
    {
        var torso = Part(BodyPartType.Torso, sideIndex: 0, guid: "70000000-0000-0000-0000-000000000001");
        var itemId = new EntityId(Guid.Parse("70000000-0000-0000-0000-000000000002"));
        var rootPartId = new EntityId(Guid.Parse("70000000-0000-0000-0000-000000000003"));

        torso.WornItems.Add(new WornItemEntry
        {
            ItemId = itemId,
            ItemPartId = itemId,
            LayerIndex = 0,
            MaterialCategory = "Metal"
        });

        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("1"), itemId, rootPartId)
        {
            IsWearable = true,
            ArmourCoverage =
            [
                new ArmourPartCoverage
                {
                    ItemPartId = rootPartId,
                    BodyPartId = torso.ComponentId,
                    CoveragePercent = 1f,
                    ThicknessAtPart = 2f,
                    ArmourVolumeAtPart = 0.001,
                    ArmourMassAtPart = 1.0,
                    MaterialStructuralStrength = 0.7,
                    MaterialDurability = 0.8,
                    MaterialDensity = 7800,
                    ProtectionRating = 1,
                    WearResistance = 1,
                    Durability = 440f,
                    MaxDurability = 1000f
                }
            ]
        };

        var storage = new ItemStorageService();
        storage.StoreItem(item);

        var creature = new CreatureEntity { SpeciesId = InitialSpeciesData.Human.Id };
        creature.SetBodyParts(new[] { torso });

        var builder = new CompactCombatConditionSnapshotBuilder(storage);
        var snapshot = builder.Build(creature, recentHit: null, InitialSpeciesData.Human.Definition);

        var row = snapshot.BodyPartStates.Single();
        Assert.Multiple(() =>
        {
            Assert.That(row.ArmourDurabilityMax, Is.EqualTo(1000.0).Within(0.01));
            Assert.That(row.ArmourDurabilityRemaining, Is.EqualTo(440.0).Within(0.01));
            Assert.That(row.ArmourState, Is.EqualTo(CompactArmourState.Damaged));
            Assert.That(row.ArmourLayers, Has.Count.EqualTo(1));
            Assert.That(row.HasArmour, Is.True);
        });
    }

    [Test]
    public void Build_ArmourLayers_OrderedInnerToOuter_ByLayerIndex()
    {
        var torso = Part(BodyPartType.Torso, sideIndex: 0, guid: "80000000-0000-0000-0000-000000000001");
        var itemOuterId = new EntityId(Guid.Parse("80000000-0000-0000-0000-000000000002"));
        var rootOuter = new EntityId(Guid.Parse("80000000-0000-0000-0000-000000000003"));
        var itemInnerId = new EntityId(Guid.Parse("80000000-0000-0000-0000-000000000004"));
        var rootInner = new EntityId(Guid.Parse("80000000-0000-0000-0000-000000000005"));

        torso.WornItems.Add(new WornItemEntry
        {
            ItemId = itemOuterId,
            ItemPartId = rootOuter,
            LayerIndex = 1,
            MaterialCategory = "Metal"
        });
        torso.WornItems.Add(new WornItemEntry
        {
            ItemId = itemInnerId,
            ItemPartId = rootInner,
            LayerIndex = 0,
            MaterialCategory = "Cloth"
        });

        static ArmourPartCoverage Cov(EntityId body, EntityId itemPart, float dur) => new()
        {
            ItemPartId = itemPart,
            BodyPartId = body,
            CoveragePercent = 1f,
            ThicknessAtPart = 1f,
            ArmourVolumeAtPart = 0.001,
            ArmourMassAtPart = 1.0,
            MaterialStructuralStrength = 0.5,
            MaterialDurability = 0.5,
            MaterialDensity = 1000,
            ProtectionRating = 1,
            WearResistance = 1,
            Durability = dur,
            MaxDurability = 100f
        };

        var itemOuter = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("1"), itemOuterId, rootOuter)
        {
            IsWearable = true,
            ArmourCoverage = [Cov(torso.ComponentId, rootOuter, 100f)]
        };
        var itemInner = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("1"), itemInnerId, rootInner)
        {
            IsWearable = true,
            ArmourCoverage = [Cov(torso.ComponentId, rootInner, 100f)]
        };

        var storage = new ItemStorageService();
        storage.StoreItem(itemOuter);
        storage.StoreItem(itemInner);

        var creature = new CreatureEntity { SpeciesId = InitialSpeciesData.Human.Id };
        creature.SetBodyParts(new[] { torso });

        var builder = new CompactCombatConditionSnapshotBuilder(storage);
        var snapshot = builder.Build(creature, recentHit: null, InitialSpeciesData.Human.Definition);
        var row = snapshot.BodyPartStates.Single();

        Assert.That(row.ArmourLayers, Has.Count.EqualTo(2));
        Assert.That(row.ArmourLayers[0].LayerIndex, Is.EqualTo(0));
        Assert.That(row.ArmourLayers[0].MaterialCategory, Is.EqualTo("Cloth"));
        Assert.That(row.ArmourLayers[1].LayerIndex, Is.EqualTo(1));
        Assert.That(row.ArmourLayers[1].MaterialCategory, Is.EqualTo("Metal"));
    }

    [Test]
    public void Build_HasArmourFalseWhenAllLayersDestroyed()
    {
        var torso = Part(BodyPartType.Torso, sideIndex: 0, guid: "81000000-0000-0000-0000-000000000001");
        var itemId = new EntityId(Guid.Parse("81000000-0000-0000-0000-000000000002"));
        var rootPartId = new EntityId(Guid.Parse("81000000-0000-0000-0000-000000000003"));

        torso.WornItems.Add(new WornItemEntry
        {
            ItemId = itemId,
            ItemPartId = rootPartId,
            LayerIndex = 0,
            MaterialCategory = "Metal"
        });

        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("1"), itemId, rootPartId)
        {
            IsWearable = true,
            ArmourCoverage =
            [
                new ArmourPartCoverage
                {
                    ItemPartId = rootPartId,
                    BodyPartId = torso.ComponentId,
                    CoveragePercent = 1f,
                    ThicknessAtPart = 2f,
                    ArmourVolumeAtPart = 0.001,
                    ArmourMassAtPart = 1.0,
                    MaterialStructuralStrength = 0.7,
                    MaterialDurability = 0.8,
                    MaterialDensity = 7800,
                    ProtectionRating = 1,
                    WearResistance = 1,
                    Durability = 0f,
                    MaxDurability = 1000f
                }
            ]
        };

        var storage = new ItemStorageService();
        storage.StoreItem(item);

        var creature = new CreatureEntity { SpeciesId = InitialSpeciesData.Human.Id };
        creature.SetBodyParts(new[] { torso });

        var builder = new CompactCombatConditionSnapshotBuilder(storage);
        var snapshot = builder.Build(creature, recentHit: null, InitialSpeciesData.Human.Definition);
        var row = snapshot.BodyPartStates.Single();

        Assert.Multiple(() =>
        {
            Assert.That(row.HasArmour, Is.False);
            Assert.That(row.ArmourLayers, Has.Count.EqualTo(1));
            Assert.That(row.ArmourLayers[0].IsDestroyed, Is.True);
        });
    }

    [Test]
    public void Build_ArmourLayerSpritePath_StructuralUsesMaterialMappedTexture()
    {
        var torso = Part(BodyPartType.Torso, sideIndex: 0, guid: "82000000-0000-0000-0000-000000000001");
        var itemId = new EntityId(Guid.Parse("82000000-0000-0000-0000-000000000002"));
        var rootPartId = new EntityId(Guid.Parse("82000000-0000-0000-0000-000000000003"));
        var defId = new DefinitionId("armour_struct_layer_test");

        torso.WornItems.Add(new WornItemEntry
        {
            ItemId = itemId,
            ItemPartId = rootPartId,
            LayerIndex = 0,
            MaterialCategory = "Metal"
        });

        var partInst = new ItemPartComponent(
            rootPartId,
            defId,
            new DefinitionId("mat_iron"),
            mq: 50,
            aq: 50,
            Transform3D.From2D(new Transform2D(0, 0, 0, 1, 1)),
            new DurabilityState(1.0),
            new InstabilityState(0),
            width: 0.5,
            height: 0.5,
            depth: 0.1);

        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("1"), itemId, rootPartId)
        {
            IsWearable = true,
            ArmourCoverage =
            [
                new ArmourPartCoverage
                {
                    ItemPartId = rootPartId,
                    BodyPartId = torso.ComponentId,
                    CoveragePercent = 1f,
                    ThicknessAtPart = 2f,
                    ArmourVolumeAtPart = 0.001,
                    ArmourMassAtPart = 1.0,
                    MaterialStructuralStrength = 0.7,
                    MaterialDurability = 0.8,
                    MaterialDensity = 7800,
                    ProtectionRating = 1,
                    WearResistance = 1,
                    Durability = 400f,
                    MaxDurability = 1000f
                }
            ]
        };
        item.Parts[rootPartId] = partInst;

        var storage = new ItemStorageService();
        storage.StoreItem(item);

        var partDef = new PartDef(
            defId,
            "Metal test",
            PartCategory.Structural,
            0.5,
            0.5,
            0.1,
            Array.Empty<AnchorDef>(),
            Array.Empty<EffectBinding>(),
            DefaultSprite: new SpriteRef("Images/Items/Parts/Structural/WrongShouldNotUse"));

        var defs = new ArmourSpriteTestDefinitionStore(defId, partDef);
        var creature = new CreatureEntity { SpeciesId = InitialSpeciesData.Human.Id };
        creature.SetBodyParts(new[] { torso });

        var builder = new CompactCombatConditionSnapshotBuilder(storage, definitionStore: defs);
        var snapshot = builder.Build(creature, recentHit: null, InitialSpeciesData.Human.Definition);

        var layer = snapshot.BodyPartStates.Single().ArmourLayers.Single();
        Assert.That(layer.SpriteAssetPath, Is.EqualTo("Images/Items/Parts/Structural/Iron"));
    }

    private static BodyPartComponent Part(BodyPartType type, int sideIndex, string guid)
    {
        return new BodyPartComponent(
            new EntityId(Guid.Parse(guid)),
            new DefinitionId(type.ToString()),
            type,
            width: 0.2,
            height: 0.3,
            depth: 0.2)
        {
            SideIndex = sideIndex
        };
    }
}

/// <summary>Minimal <see cref="IDefinitionStore"/> for armour sprite snapshot tests.</summary>
file sealed class ArmourSpriteTestDefinitionStore : IDefinitionStore
{
    private readonly DefinitionId _partId;
    private readonly PartDef _part;

    public ArmourSpriteTestDefinitionStore(DefinitionId partId, PartDef part)
    {
        _partId = partId;
        _part = part;
    }

    public DefinitionVersion DefinitionVersion => new("t");
    public HardLimitsDef Limits => DefaultHardLimits.Create();

    public MaterialDef GetMaterial(DefinitionId id) =>
        TryGetMaterial(id, out var m) ? m : throw new KeyNotFoundException(id.Value);
    public PartDef GetPart(DefinitionId id) => TryGetPart(id, out var p) ? p : throw new KeyNotFoundException(id.Value);
    public EffectDef GetEffect(DefinitionId id) => throw new NotSupportedException();
    public SkillDef GetSkill(DefinitionId id) => throw new NotSupportedException();
    public ProcessingRecipeDef GetProcessingRecipe(DefinitionId id) => throw new NotSupportedException();
    public ProcessingStationDef GetProcessingStation(DefinitionId id) => throw new NotSupportedException();

    public bool TryGetMaterial(DefinitionId id, out MaterialDef material)
    {
        if (id.Value == "mat_iron")
        {
            material = new MaterialDef(
                Id: id,
                DisplayName: "Iron",
                BaseProps: new MaterialProps(
                    Density: 7.8, StructuralStrength: 0.7, Durability: 0.8, Flexibility: 0.3,
                    MagicalAffinity: 0.2, MagicalConductivity: 0.4, Stability: 60.0, InherentEssence: 5.0),
                Category: MaterialCategory.RefinedMetal,
                StructuralSwatchSprites: new[] { new SpriteRef("Images/Items/Parts/Structural/Iron") });
            return true;
        }

        material = default!;
        return false;
    }

    public bool TryGetPart(DefinitionId id, out PartDef part)
    {
        if (id == _partId)
        {
            part = _part;
            return true;
        }

        part = default!;
        return false;
    }

    public bool TryGetEffect(DefinitionId id, out EffectDef effect)
    {
        effect = default!;
        return false;
    }

    public bool TryGetSkill(DefinitionId id, out SkillDef skill)
    {
        skill = default!;
        return false;
    }

    public bool TryGetProcessingRecipe(DefinitionId id, out ProcessingRecipeDef recipe)
    {
        recipe = default!;
        return false;
    }

    public bool TryGetProcessingStation(DefinitionId id, out ProcessingStationDef station)
    {
        station = default!;
        return false;
    }

    public IReadOnlyList<MaterialDef> GetAllMaterials() => Array.Empty<MaterialDef>();
    public IReadOnlyList<PartDef> GetAllParts() => Array.Empty<PartDef>();

    public IEnumerable<ProcessingRecipeDef> GetRecipesForMaterial(DefinitionId materialId) =>
        Enumerable.Empty<ProcessingRecipeDef>();

    public ProcessingRecipeDef GetRecipeForMaterialAndProcess(DefinitionId materialId, ProcessType processType) =>
        throw new NotSupportedException();

    public IEnumerable<ProcessType> GetAvailableProcessTypesForMaterial(DefinitionId materialId) =>
        Enumerable.Empty<ProcessType>();
}
