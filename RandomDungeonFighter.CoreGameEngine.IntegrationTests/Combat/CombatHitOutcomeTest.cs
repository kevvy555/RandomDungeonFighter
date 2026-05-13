using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Combat.Injuries;
using RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;
using RandomDungeonFighter.CoreGameEngine.Items.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Events;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Combat;

[TestFixture]
public class CombatHitOutcomeTest
{
    [Test]
    public void From_CopiesListData_ReportReset_DoesNotAffectOutcome()
    {
        var report = new DamageReport();
        var hitPart = new BodyPartComponent(
            EntityId.New(), new DefinitionId("mat_flesh"), BodyPartType.Torso,
            width: 1.0, height: 1.0, depth: 1.0);
        report.HitBodyPart = hitPart;
        report.DamageAfterArmour = 12.5;
        report.WoundSeverityResult = WoundSeverity.Cut;
        report.PenetrationDepthResult = PenetrationDepth.Flesh;
        report.BleedRateChange = 0.01;
        report.IsLethal = false;

        var organ = new BodyPartComponent(
            EntityId.New(), new DefinitionId("mat_organ"), BodyPartType.Head,
            width: 0.1, height: 0.1, depth: 0.1)
        {
            OrganType = "Heart"
        };
        report.OrgansHit.Add(organ);

        report.ArmourBreakEntries.Add(new ArmourBreakEntry
        {
            BrokenPartId = EntityId.New(),
            ArmourItemId = EntityId.New(),
            MaterialId = new DefinitionId("mat_iron"),
            ExposedBodyParts = { EntityId.New() }
        });

        report.InjuryEffectsTriggered.Add(new InjuryEffect
        {
            AffectedStat = "Speed",
            Multiplier = 0.8,
            SourcePartType = BodyPartType.UpperArm,
            TriggeringSeverity = WoundSeverity.Cut
        });

        report.DeathTimersStarted.Add(new DeathTimer
        {
            OrganType = "Heart",
            RemainingGameSeconds = 5.0
        });

        report.ArmourPartialCoverageBypassCount = 2;

        var packet = new DamagePacket
        {
            AttackerId = default,
            RawDamage = 20.0,
            StrikeIntensity = 20.0,
            WeaponSurfaceHardness = 0.0,
            WeaponType = WeaponType.Slashing
        };

        var outcome = CombatHitOutcome.From(report, packet, null);

        Assert.Multiple(() =>
        {
            Assert.That(outcome.OrgansHit, Has.Count.EqualTo(1));
            Assert.That(outcome.ArmourBreakEntries, Has.Count.EqualTo(1));
            Assert.That(outcome.ArmourBreakEntries[0].ExposedBodyParts, Has.Count.EqualTo(1));
            Assert.That(outcome.InjuryEffectsTriggered, Has.Count.EqualTo(1));
            Assert.That(outcome.DeathTimersStarted, Has.Count.EqualTo(1));
            Assert.That(outcome.ArmourPartialCoverageBypassCount, Is.EqualTo(2));
        });

        report.Reset();

        Assert.Multiple(() =>
        {
            Assert.That(outcome.OrgansHit, Has.Count.EqualTo(1));
            Assert.That(outcome.OrgansHit[0].OrganType, Is.EqualTo("Heart"));
            Assert.That(outcome.ArmourBreakEntries, Has.Count.EqualTo(1));
            Assert.That(outcome.InjuryEffectsTriggered, Has.Count.EqualTo(1));
            Assert.That(outcome.DeathTimersStarted, Has.Count.EqualTo(1));
            Assert.That(outcome.DamageForFeedback, Is.EqualTo(12.5));
        });
    }

    [Test]
    public void From_NoHitBody_DamageForFeedback_IsZero()
    {
        var report = new DamageReport
        {
            HitBodyPart = null,
            DamageAfterArmour = 5.0,
            WoundSeverityResult = WoundSeverity.None
        };

        var packet = new DamagePacket
        {
            AttackerId = default,
            RawDamage = 10.0,
            StrikeIntensity = 10.0,
            WeaponType = WeaponType.Blunt
        };

        var outcome = CombatHitOutcome.From(report, packet, null);
        Assert.That(outcome.StrikeLanded, Is.False);
        Assert.That(outcome.DamageForFeedback, Is.EqualTo(0.0));
        Assert.That(outcome.DamageAfterArmour, Is.EqualTo(5.0));
        Assert.That(outcome.AttackerWeaponWearApplied, Is.False);
        Assert.That(outcome.AttackerWeaponRootSpentAfterWear, Is.False);
    }

    [Test]
    public void From_with_attacker_weapon_wear_sets_flags_when_root_spent()
    {
        var report = new DamageReport
        {
            HitBodyPart = null,
            DamageAfterArmour = 0.0,
            WoundSeverityResult = WoundSeverity.None
        };
        var packet = new DamagePacket
        {
            AttackerId = default,
            RawDamage = 1.0,
            StrikeIntensity = 1.0,
            WeaponType = WeaponType.Blunt
        };

        var root = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("1"), EntityId.New(), root);
        item.Parts[root] = new ItemPartComponent(
            root,
            new DefinitionId("p"),
            new DefinitionId("mat_flesh"),
            mq: 1,
            aq: 1,
            transform: new Transform3D(0, 0, 0, 0, 1, 1, 1),
            durability: new DurabilityState(0.0),
            instability: new InstabilityState(0),
            width: 0.1,
            height: 0.1,
            depth: 0.1,
            densityResolver: _ => 1000.0);

        var wear = new DurabilityWearResult(
            item,
            Array.Empty<EntityId>(),
            Array.Empty<EntityId>(),
            1.0,
            0.0,
            Array.Empty<PartConditionChange>(),
            Array.Empty<IGameEvent>());

        var outcome = CombatHitOutcome.From(report, packet, null, wear);
        Assert.That(outcome.AttackerWeaponWearApplied, Is.True);
        Assert.That(outcome.AttackerWeaponRootSpentAfterWear, Is.True);
    }
}
