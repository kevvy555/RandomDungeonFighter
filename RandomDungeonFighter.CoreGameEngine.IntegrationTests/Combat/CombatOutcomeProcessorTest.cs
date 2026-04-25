using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Services;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Combat;

[TestFixture]
public class CombatOutcomeProcessorTest
{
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
}
