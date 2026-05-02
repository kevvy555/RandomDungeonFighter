using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Combat;

[TestFixture]
public sealed class WeaponMeleeHitboxModelTest
{
    private static ItemInstance BuildSinglePartWeapon()
    {
        var partId = EntityId.New();
        var itemId = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("1"), itemId, partId) { Name = "ChannelTestWeapon" };
        item.Parts[partId] = new ItemPartComponent(
            partId,
            new DefinitionId("part_0"),
            new DefinitionId("mat_flesh"),
            mq: 100,
            aq: 100,
            transform: new Transform3D(0, 0.2, 0, 0, 1, 1, 1),
            durability: new DurabilityState(1.0),
            instability: new InstabilityState(0),
            width: 0.03,
            height: 0.4,
            depth: 0.1,
            densityResolver: _ => 1000.0);
        return item;
    }

    [Test]
    public void BuildFromWeaponParts_whenChannelEnabled_phaseChangesRotationVersusNoPhase()
    {
        var prevUse = CombatMotionSettings.UseCombatChannelForWeapon;
        try
        {
            CombatMotionSettings.UseCombatChannelForWeapon = true;
            var weapon = BuildSinglePartWeapon();
            var noPhase = WeaponMeleeHitboxBuilder.BuildFromWeaponParts(
                weapon, 0f, 0f, 0f, 5f, MeleeSwingType.Forward, defs: null, swingTimelinePhase01: null);
            var phaseStart = WeaponMeleeHitboxBuilder.BuildFromWeaponParts(
                weapon, 0f, 0f, 0f, 5f, MeleeSwingType.Forward, defs: null, swingTimelinePhase01: 0f);

            Assert.That(noPhase.Count, Is.EqualTo(1));
            Assert.That(phaseStart.Count, Is.EqualTo(1));

            var expectedDelta = CombatPoseSampler.SampleWeaponAssemblyRotationDeltaRadians(MeleeSwingType.Forward, 0f);
            Assert.That(MathF.Abs(expectedDelta), Is.GreaterThan(0.01f));
            Assert.That(phaseStart[0].RotationRadians - noPhase[0].RotationRadians,
                Is.EqualTo(expectedDelta).Within(1e-3f));
        }
        finally
        {
            CombatMotionSettings.UseCombatChannelForWeapon = prevUse;
        }
    }

    [Test]
    public void BuildFromWeaponParts_whenChannelDisabled_phaseIgnored()
    {
        var prevUse = CombatMotionSettings.UseCombatChannelForWeapon;
        try
        {
            CombatMotionSettings.UseCombatChannelForWeapon = false;
            var weapon = BuildSinglePartWeapon();
            var noPhase = WeaponMeleeHitboxBuilder.BuildFromWeaponParts(
                weapon, 0f, 0f, 0f, 5f, MeleeSwingType.Forward, defs: null, swingTimelinePhase01: null);
            var phaseStart = WeaponMeleeHitboxBuilder.BuildFromWeaponParts(
                weapon, 0f, 0f, 0f, 5f, MeleeSwingType.Forward, defs: null, swingTimelinePhase01: 0f);

            Assert.That(phaseStart[0].RotationRadians, Is.EqualTo(noPhase[0].RotationRadians).Within(1e-5f));
        }
        finally
        {
            CombatMotionSettings.UseCombatChannelForWeapon = prevUse;
        }
    }

    private static ItemInstance BuildTwoPartCollinearWeapon()
    {
        var haftId = EntityId.New();
        var headId = EntityId.New();
        var itemId = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("1"), itemId, haftId) { Name = "CollinearAxe" };
        item.Parts[haftId] = new ItemPartComponent(
            haftId,
            new DefinitionId("part_haft"),
            new DefinitionId("mat_flesh"),
            mq: 100,
            aq: 100,
            transform: new Transform3D(0, 0.12, 0, 0, 1, 1, 1),
            durability: new DurabilityState(1.0),
            instability: new InstabilityState(0),
            width: 0.04,
            height: 0.22,
            depth: 0.08,
            densityResolver: _ => 1000.0);
        item.Parts[headId] = new ItemPartComponent(
            headId,
            new DefinitionId("part_head"),
            new DefinitionId("mat_flesh"),
            mq: 100,
            aq: 100,
            transform: new Transform3D(0, 0.38, 0, 0, 1, 1, 1),
            durability: new DurabilityState(1.0),
            instability: new InstabilityState(0),
            width: 0.1,
            height: 0.14,
            depth: 0.08,
            densityResolver: _ => 1000.0);
        return item;
    }

    [Test]
    public void BuildFromWeaponParts_collinear_parts_share_hitbox_rotation_side_swing()
    {
        var weapon = BuildTwoPartCollinearWeapon();
        var boxes = WeaponMeleeHitboxBuilder.BuildFromWeaponParts(
            weapon, 5f, 5f, 0f, 5f, MeleeSwingType.Side, defs: null, swingTimelinePhase01: null);
        Assert.That(boxes.Count, Is.EqualTo(2));
        var r0 = boxes[0].RotationRadians;
        var r1 = boxes[1].RotationRadians;
        var d = MathF.Abs(r0 - r1);
        d = MathF.Min(d, MathF.Abs(d - MathF.PI * 2f));
        Assert.That(d, Is.LessThan(0.05f), "OBB long axes should align with the same radial from grip.");
    }

    [Test]
    public void BuildFromWeaponParts_collinear_parts_share_hitbox_rotation_whirl_swing()
    {
        var weapon = BuildTwoPartCollinearWeapon();
        var boxes = WeaponMeleeHitboxBuilder.BuildFromWeaponParts(
            weapon, 5f, 5f, 0f, 5f, MeleeSwingType.Whirl, defs: null, swingTimelinePhase01: null);
        Assert.That(boxes.Count, Is.EqualTo(2));
        var r0 = boxes[0].RotationRadians;
        var r1 = boxes[1].RotationRadians;
        var d = MathF.Abs(r0 - r1);
        d = MathF.Min(d, MathF.Abs(d - MathF.PI * 2f));
        Assert.That(d, Is.LessThan(0.05f), "OBB long axes should align with the same radial from grip.");
    }
}
