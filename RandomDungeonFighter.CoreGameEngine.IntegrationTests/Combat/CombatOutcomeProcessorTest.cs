using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Combat;

[TestFixture]
public class CombatOutcomeProcessorTest
{
    private static DamagePacket Packet(
        double rawDamage,
        double strikeIntensity,
        double weaponSurfaceHardness,
        double weaponMass,
        double weaponContactVolume,
        WeaponType weaponType = WeaponType.Blunt) => new()
    {
        AttackerId = default,
        RawDamage = rawDamage,
        StrikeIntensity = strikeIntensity,
        WeaponSurfaceHardness = weaponSurfaceHardness,
        WeaponType = weaponType,
        WeaponMass = weaponMass,
        WeaponContactVolume = weaponContactVolume
    };

    [Test]
    public void ProcessOutcome_AppliesArmourDurabilityDeltas_FromItemStorage()
    {
        var storage = new ItemStorageService();
        var equip = new EquipService();
        var deathTimers = new DeathTimerService();
        var critical = new CriticalInjuryService(deathTimers);
        var severance = new SeveranceService(equip);
        var processor = new CombatOutcomeProcessor(severance, equip, critical, storage);

        var itemId = EntityId.New();
        var partId = EntityId.New();
        var bodyPartId = EntityId.New();

        var item = new ItemInstance(
            new SchemaVersion(1),
            new DefinitionVersion("1"),
            itemId,
            partId)
        {
            ArmourCoverage =
            [
                new ArmourPartCoverage
                {
                    ItemPartId = partId,
                    BodyPartId = bodyPartId,
                    CoveragePercent = 1f,
                    ThicknessAtPart = 2f,
                    ArmourVolumeAtPart = 0.001,
                    ArmourMassAtPart = 1.0,
                    MaterialStructuralStrength = 0.7,
                    MaterialDurability = 0.8,
                    MaterialDensity = 7800,
                    ProtectionRating = 1,
                    WearResistance = 1,
                    Durability = 100f,
                    MaxDurability = 100f
                }
            ]
        };
        storage.StoreItem(item);

        var torso = new BodyPartComponent(
            bodyPartId,
            new DefinitionId("mat_flesh"),
            BodyPartType.Torso,
            1.0,
            1.0,
            1.0,
            _ => 1000.0);
        var creature = new CreatureEntity { SpeciesId = "test", MaxHealth = 100f };
        creature.SetBodyParts(new[] { torso });

        var report = new DamageReport
        {
            HitBodyPart = torso,
            WoundSeverityResult = WoundSeverity.None,
            DamageAfterArmour = 5.0
        };
        report.ArmourDurabilityDeltas.Add(new ArmourDurabilityDelta
        {
            ArmourItemId = itemId,
            ItemPartId = partId,
            BodyPartId = bodyPartId,
            DurabilityLoss = 30f
        });

        _ = processor.ProcessOutcome(
            creature,
            report,
            CombatSource.FromCreature(EntityId.New(), "Tester"),
            null);

        Assert.That(item.ArmourCoverage![0].Durability, Is.EqualTo(70f));
    }

    [Test]
    public void ProcessOutcome_RepeatedHits_ProducesIntermediateArmourDurabilityValuesInSnapshot()
    {
        var storage = new ItemStorageService();
        var equip = new EquipService();
        var deathTimers = new DeathTimerService();
        var critical = new CriticalInjuryService(deathTimers);
        var severance = new SeveranceService(equip);
        var processor = new CombatOutcomeProcessor(severance, equip, critical, storage);
        var resolver = new ArmourResolutionService();

        var itemId = EntityId.New();
        var partId = EntityId.New();
        var bodyPartId = EntityId.New();

        var item = new ItemInstance(
            new SchemaVersion(1),
            new DefinitionVersion("1"),
            itemId,
            partId)
        {
            IsWearable = true,
            ArmourCoverage =
            [
                new ArmourPartCoverage
                {
                    ItemPartId = partId,
                    BodyPartId = bodyPartId,
                    CoveragePercent = 1f,
                    ThicknessAtPart = 4f,
                    ArmourVolumeAtPart = 0.0015,
                    ArmourMassAtPart = 7.0,
                    MaterialStructuralStrength = 0.7,
                    MaterialDurability = 0.8,
                    MaterialDensity = 7800,
                    ProtectionRating = 1,
                    WearResistance = 1,
                    Durability = 100f,
                    MaxDurability = 100f
                }
            ]
        };
        storage.StoreItem(item);

        var torso = new BodyPartComponent(
            bodyPartId,
            new DefinitionId("mat_flesh"),
            BodyPartType.Torso,
            1.0,
            1.0,
            1.0,
            _ => 1000.0);
        torso.WornItems.Add(new WornItemEntry
        {
            ItemId = itemId,
            ItemPartId = partId,
            LayerIndex = 0,
            MaterialCategory = "Metal"
        });

        var creature = new CreatureEntity { SpeciesId = "test", MaxHealth = 100f };
        creature.SetBodyParts(new[] { torso });

        var observedDurability = new List<float>();
        for (var i = 0; i < 15; i++)
        {
            var layer = new ArmourWornLayer
            {
                ArmourItemId = itemId,
                MaterialId = new DefinitionId("mat_steel"),
                Coverage = item.ArmourCoverage![0]
            };
            var result = resolver.Resolve(
                torso,
                Packet(18.0, 1.0, 0.2, 1.0, 0.0002),
                new List<ArmourWornLayer> { layer },
                new Random(i + 10));

            var report = new DamageReport
            {
                HitBodyPart = torso,
                WoundSeverityResult = WoundSeverity.None,
                DamageAfterArmour = result.DamageAfterArmour
            };
            report.ArmourDurabilityDeltas.AddRange(result.DurabilityDeltas);
            report.ArmourBreakEntries.AddRange(result.BreakEntries);
            report.ArmourPartialCoverageBypassCount = result.PartialCoverageBypassCount;

            _ = processor.ProcessOutcome(
                creature,
                report,
                CombatSource.FromCreature(EntityId.New(), "Tester"),
                null);

            observedDurability.Add(item.ArmourCoverage[0].Durability);
            if (item.ArmourCoverage[0].Durability <= 0f)
                break;
        }

        var snapshot = new CompactCombatConditionSnapshotBuilder(storage)
            .Build(creature, recentHit: null, speciesDefinition: null);
        var row = snapshot.BodyPartStates.Single();

        Assert.Multiple(() =>
        {
            Assert.That(observedDurability, Has.Count.GreaterThan(2));
            Assert.That(observedDurability[0], Is.LessThan(100f).And.GreaterThan(0f));
            Assert.That(observedDurability.Any(v => v > 0f && v < 100f), Is.True);
            Assert.That(row.ArmourDurabilityRemaining, Is.Not.Null);
            Assert.That(row.ArmourDurabilityMax, Is.EqualTo(100.0).Within(0.01));
            Assert.That(row.ArmourDurabilityRemaining, Is.GreaterThan(0.0).And.LessThan(100.0));
        });
    }

    [Test]
    public void ProcessOutcome_WhenArmourDestroyed_MarksScrap_Unequips_AndDropsItem()
    {
        var storage = new ItemStorageService();
        var equip = new EquipService();
        var deathTimers = new DeathTimerService();
        var critical = new CriticalInjuryService(deathTimers);
        var severance = new SeveranceService(equip);
        var processor = new CombatOutcomeProcessor(severance, equip, critical, storage);
        var dropped = new List<DroppedItemEntity>();
        processor.WorldDropService = new WorldDropService(
            dropped,
            new List<ResourceChunkEntity>(),
            new List<PlacedObject>());

        var itemId = EntityId.New();
        var partId = EntityId.New();
        var bodyPartId = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("1"), itemId, partId)
        {
            IsWearable = true,
            ArmourCoverage =
            [
                new ArmourPartCoverage
                {
                    ItemPartId = partId,
                    BodyPartId = bodyPartId,
                    CoveragePercent = 1f,
                    ThicknessAtPart = 2f,
                    ArmourVolumeAtPart = 0.001,
                    ArmourMassAtPart = 1.0,
                    MaterialStructuralStrength = 0.7,
                    MaterialDurability = 0.8,
                    MaterialDensity = 7800,
                    ProtectionRating = 1,
                    WearResistance = 1,
                    Durability = 5f,
                    MaxDurability = 5f
                }
            ]
        };
        storage.StoreItem(item);

        var torso = new BodyPartComponent(
            bodyPartId,
            new DefinitionId("mat_flesh"),
            BodyPartType.Torso,
            1.0, 1.0, 1.0,
            _ => 1000.0);
        torso.WornItems.Add(new WornItemEntry
        {
            ItemId = itemId,
            ItemPartId = partId,
            LayerIndex = 0,
            MaterialCategory = "Metal"
        });

        var creature = new CreatureEntity { SpeciesId = "test", MaxHealth = 100f, X = 12f, Y = 8f, Z = 3f };
        creature.SetBodyParts(new[] { torso });

        var report = new DamageReport
        {
            HitBodyPart = torso,
            WoundSeverityResult = WoundSeverity.None,
            DamageAfterArmour = 1.0
        };
        report.ArmourDurabilityDeltas.Add(new ArmourDurabilityDelta
        {
            ArmourItemId = itemId,
            ItemPartId = partId,
            BodyPartId = bodyPartId,
            DurabilityLoss = 10f
        });
        report.ArmourBreakEntries.Add(new ArmourBreakEntry
        {
            ArmourItemId = itemId,
            BrokenPartId = partId,
            MaterialId = new DefinitionId("mat_steel"),
            ExposedBodyParts = new List<EntityId> { bodyPartId }
        });

        _ = processor.ProcessOutcome(
            creature,
            report,
            CombatSource.FromCreature(EntityId.New(), "Tester"),
            null);

        Assert.Multiple(() =>
        {
            Assert.That(item.IsScrap, Is.True);
            Assert.That(item.IsWearable, Is.False);
            Assert.That(item.PhysicalLifecycleState, Is.EqualTo(RandomDungeonFighter.CoreGameEngine.Items.Common.LifecycleState.Destroyed));
            Assert.That(torso.WornItems, Is.Empty);
            Assert.That(dropped, Has.Count.EqualTo(1));
            Assert.That(dropped[0].ItemId, Is.EqualTo(itemId));
            Assert.That(dropped[0].DepthLevel, Is.EqualTo(3));
        });
    }
}
