using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Combat.Motion;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Combat;

[TestFixture]
public sealed class WeaponMeleeHitboxModelTest
{
    private static readonly AttackMotionPhase ForwardPhase = AttackMotionScripts.Forward.Phases[0];
    private static readonly AttackMotionPhase SidePhase = AttackMotionScripts.Side.Phases[0];
    private static readonly AttackMotionPhase WhirlSpinPhase = AttackMotionScripts.Whirl.Phases[1];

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
    public void AttackMotionScripts_forward_side_whirl_share_standard_contact_geometry()
    {
        var f = AttackMotionScripts.Forward.Phases[0].Geometry;
        var s = AttackMotionScripts.Side.Phases[0].Geometry;
        var w = AttackMotionScripts.Whirl.Phases[1].Geometry;
        Assert.That(f, Is.EqualTo(s));
        Assert.That(s, Is.EqualTo(w));
    }

    [Test]
    public void BuildFromWeaponParts_produces_one_hitbox_per_part()
    {
        var weapon = BuildSinglePartWeapon();
        var boxes = WeaponMeleeHitboxBuilder.BuildFromWeaponParts(
            weapon, 0f, 0f, 0f, 5f, ForwardPhase.Shape, ForwardPhase.Geometry);
        Assert.That(boxes.Count, Is.EqualTo(1));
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
            weapon, 5f, 5f, 0f, 5f, SidePhase.Shape, SidePhase.Geometry);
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
            weapon, 5f, 5f, 0f, 5f, WhirlSpinPhase.Shape, WhirlSpinPhase.Geometry);
        Assert.That(boxes.Count, Is.EqualTo(2));
        var r0 = boxes[0].RotationRadians;
        var r1 = boxes[1].RotationRadians;
        var d = MathF.Abs(r0 - r1);
        d = MathF.Min(d, MathF.Abs(d - MathF.PI * 2f));
        Assert.That(d, Is.LessThan(0.05f), "OBB long axes should align with the same radial from grip.");
    }

    [Test]
    public void BuildFromWeaponParts_WithHalfLengthScale_HalfWidthProportionallyReduced()
    {
        // Part height 0.4 m, MetresPerTile 0.5 → unscaled lengthTiles = 0.8;
        // halfExtentA = 0.4 dominates over contact band (~0.045), so HalfWidth ≈ 0.4 tiles.
        // With scale = 0.5: halfExtentA = 0.2, still dominates → HalfWidth ≈ 0.2 tiles.
        var weapon = BuildSinglePartWeapon();
        const float scale = 0.5f;
        var unscaled = WeaponMeleeHitboxBuilder.BuildFromWeaponParts(
            weapon, 0f, 0f, 0f, 5f, ForwardPhase.Shape, ForwardPhase.Geometry);
        var scaled = WeaponMeleeHitboxBuilder.BuildFromWeaponParts(
            weapon, 0f, 0f, 0f, 5f, ForwardPhase.Shape, ForwardPhase.Geometry, weaponLengthScale: scale);
        Assert.That(scaled[0].HalfWidth, Is.LessThan(unscaled[0].HalfWidth));
        Assert.That(scaled[0].HalfWidth, Is.EqualTo(unscaled[0].HalfWidth * scale).Within(1e-4f));
    }

    [Test]
    public void BuildFromWeaponParts_WithZeroLengthScale_HalfWidthIsPositive()
    {
        // Zero scale is clamped so the OBB never fully collapses; minimum contact band keeps it positive.
        var weapon = BuildSinglePartWeapon();
        var result = WeaponMeleeHitboxBuilder.BuildFromWeaponParts(
            weapon, 0f, 0f, 0f, 5f, ForwardPhase.Shape, ForwardPhase.Geometry, weaponLengthScale: 0f);
        Assert.That(result[0].HalfWidth, Is.GreaterThan(0f));
    }

    [Test]
    public void BuildFromWeaponParts_WithHalfLengthScale_CenterYIsScaled()
    {
        // Part transform at (0, 0.2) -> dTilesY = 0.4 tiles (facing=0, north).
        // Weapon origin at (0, 0). Unscaled CenterY = 0.4.
        // With weaponLengthScale = 0.5 the centre must shift to 0.2 tiles from origin.
        var weapon = BuildSinglePartWeapon();
        const float scale = 0.5f;
        var unscaled = WeaponMeleeHitboxBuilder.BuildFromWeaponParts(
            weapon, 0f, 0f, 0f, 5f, ForwardPhase.Shape, ForwardPhase.Geometry);
        var scaled = WeaponMeleeHitboxBuilder.BuildFromWeaponParts(
            weapon, 0f, 0f, 0f, 5f, ForwardPhase.Shape, ForwardPhase.Geometry, weaponLengthScale: scale);
        var unscaledDist = MathF.Sqrt(unscaled[0].CenterX * unscaled[0].CenterX
                                      + unscaled[0].CenterY * unscaled[0].CenterY);
        var scaledDist = MathF.Sqrt(scaled[0].CenterX * scaled[0].CenterX
                                    + scaled[0].CenterY * scaled[0].CenterY);
        Assert.That(scaledDist, Is.EqualTo(unscaledDist * scale).Within(1e-4f));
    }

    [Test]
    public void BuildFromWeaponParts_WeaponLengthScale_NotMaskedWhenContactBandNearlyMatchesLength()
    {
        // Weapon with halfExtentAFull (0.05 tiles) only slightly larger than halfExtentB (0.045 tiles).
        // At scale = 0.809 the old code applied scale before Max: scaled A = 0.04045 < B = 0.045
        // so B won the Max and the scale had no visible effect on HalfWidth (bug).
        // New code computes Max from full dimensions then scales: halfAlong = 0.05 * 0.809 = 0.04045.
        var partId = EntityId.New();
        var itemId = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("1"), itemId, partId)
            { Name = "CompactWeapon" };
        item.Parts[partId] = new ItemPartComponent(
            partId,
            new DefinitionId("part_0"),
            new DefinitionId("mat_iron"),
            mq: 100,
            aq: 100,
            transform: new Transform3D(0, 0.2, 0, 0, 1, 1, 1),
            durability: new DurabilityState(1.0),
            instability: new InstabilityState(0),
            width: 0.03,
            height: 0.05,   // 0.1 tiles -> halfExtentA = 0.05 (barely above halfExtentB = 0.045)
            depth: 0.03,
            densityResolver: _ => 1000.0);
        const float scale = 0.809f;
        var unscaled = WeaponMeleeHitboxBuilder.BuildFromWeaponParts(
            item, 0f, 0f, 0f, 5f, ForwardPhase.Shape, ForwardPhase.Geometry);
        var scaled = WeaponMeleeHitboxBuilder.BuildFromWeaponParts(
            item, 0f, 0f, 0f, 5f, ForwardPhase.Shape, ForwardPhase.Geometry, weaponLengthScale: scale);
        Assert.That(scaled[0].HalfWidth, Is.LessThan(unscaled[0].HalfWidth));
        Assert.That(scaled[0].HalfWidth, Is.EqualTo(unscaled[0].HalfWidth * scale).Within(1e-4f));
    }
}
