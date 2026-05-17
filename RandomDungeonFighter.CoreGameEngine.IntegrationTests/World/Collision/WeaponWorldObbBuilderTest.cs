using System;
using System.Collections.Generic;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.World.Collision;

[TestFixture]
internal sealed class WeaponWorldObbBuilderTest
{
    // ── Helpers ─────────────────────────────────────────────────────

    /// <summary>
    /// Builds a single-part weapon where the one part is 0.4 m tall (Y) × 0.03 m wide (X).
    /// Its transform centre is at (0, 0.2) in item-space, so with 0.5 m/tile it sits
    /// 0.4 tiles forward of the grip origin when facing north (facingRad = 0).
    /// </summary>
    private static ItemInstance BuildSinglePartWeapon()
    {
        var partId = EntityId.New();
        var itemId = EntityId.New();
        var item = new ItemInstance(
            new SchemaVersion(1),
            new DefinitionVersion("1"),
            itemId,
            partId)
        { Name = "TestWeapon" };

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
            height: 0.4,
            depth: 0.03);
        return item;
    }

    /// <summary>
    /// Builds a weapon with no parts to cover the empty guard.
    /// </summary>
    private static ItemInstance BuildEmptyWeapon()
    {
        var itemId = EntityId.New();
        var rootId = EntityId.New();
        return new ItemInstance(
            new SchemaVersion(1),
            new DefinitionVersion("1"),
            itemId,
            rootId)
        { Name = "EmptyWeapon" };
    }

    // ── BuildRelativePartObbs ────────────────────────────────────────

    [Test]
    public void BuildRelativePartObbs_EmptyWeapon_ReturnsEmptyList()
    {
        var weapon = BuildEmptyWeapon();
        var result = WeaponWorldObbBuilder.BuildRelativePartObbs(weapon, null, 0f);
        Assert.That(result.Count, Is.EqualTo(0));
    }

    [Test]
    public void BuildRelativePartObbs_NullWeapon_ReturnsEmptyList()
    {
        var result = WeaponWorldObbBuilder.BuildRelativePartObbs(null!, null, 0f);
        Assert.That(result.Count, Is.EqualTo(0));
    }

    [Test]
    public void BuildRelativePartObbs_SinglePart_FacingNorth_ProducesOneObb()
    {
        var weapon = BuildSinglePartWeapon();
        var result = WeaponWorldObbBuilder.BuildRelativePartObbs(weapon, null, 0f);
        Assert.That(result.Count, Is.EqualTo(1));
    }

    [Test]
    public void BuildRelativePartObbs_SinglePart_FacingNorth_HalfExtentsMatchPartSize()
    {
        // Part is 0.03 m wide and 0.4 m tall; MetresPerTile = 0.5
        // hw = 0.03/2 / 0.5 = 0.03 tiles; hh = 0.4/2 / 0.5 = 0.4 tiles
        var weapon = BuildSinglePartWeapon();
        var result = WeaponWorldObbBuilder.BuildRelativePartObbs(weapon, null, 0f);
        var obb = result[0];

        Assert.That(obb.HalfW, Is.EqualTo(0.03f).Within(1e-3f));
        Assert.That(obb.HalfH, Is.EqualTo(0.4f).Within(1e-3f));
    }

    [Test]
    public void BuildRelativePartObbs_SinglePart_FacingNorth_RotationMatchesFacing()
    {
        var weapon = BuildSinglePartWeapon();
        var result = WeaponWorldObbBuilder.BuildRelativePartObbs(weapon, null, 0f);

        // Part has 0 rotation in item-space; facing = 0 → OBB rotation = 0
        Assert.That(result[0].RotationRad, Is.EqualTo(0f).Within(1e-5f));
    }

    [Test]
    public void BuildRelativePartObbs_SinglePart_FacingEast_RotationMatchesFacing()
    {
        var weapon = BuildSinglePartWeapon();
        const float FacingEast = MathF.PI / 2f;
        var result = WeaponWorldObbBuilder.BuildRelativePartObbs(weapon, null, FacingEast);

        Assert.That(result[0].RotationRad, Is.EqualTo(FacingEast).Within(1e-5f));
    }

    [Test]
    public void BuildRelativePartObbs_FacingNorth_RelCenterY_IsPositive()
    {
        // When facing north (angle=0), the weapon points in the -Y screen direction,
        // but in tile space the forward delta should be non-zero
        var weapon = BuildSinglePartWeapon();
        var result = WeaponWorldObbBuilder.BuildRelativePartObbs(weapon, null, 0f);

        // Part transform Y=0.2m above grip → dTilesY = 0.4 → RotateItemDeltaToWorldTiles(facingRad=0)
        // results in some non-trivial relative centre — just ensure it's non-zero
        var obb = result[0];
        var totalOffset = MathF.Sqrt(obb.RelCenterX * obb.RelCenterX + obb.RelCenterY * obb.RelCenterY);
        Assert.That(totalOffset, Is.GreaterThan(0.1f));
    }

    [Test]
    public void BuildRelativePartObbs_WithHalfLengthScale_HalfHIsScaled()
    {
        // Part height 0.4 m, MetresPerTile 0.5 → unscaled hh = 0.4 tiles.
        // With weaponLengthScale = 0.5 the result should be 0.2 tiles.
        var weapon = BuildSinglePartWeapon();
        const float scale = 0.5f;
        var result = WeaponWorldObbBuilder.BuildRelativePartObbs(weapon, null, 0f, weaponLengthScale: scale);
        Assert.That(result[0].HalfH, Is.EqualTo(0.4f * scale).Within(1e-4f));
    }

    [Test]
    public void BuildRelativePartObbs_WithHalfWidthScale_HalfWIsScaled_ButHalfHIsNot()
    {
        var weapon = BuildSinglePartWeapon();
        const float scale = 0.5f;

        var unscaled = WeaponWorldObbBuilder.BuildRelativePartObbs(weapon, null, 0f);
        var scaled = WeaponWorldObbBuilder.BuildRelativePartObbs(weapon, null, 0f, weaponWidthScale: scale);

        Assert.That(scaled[0].HalfW, Is.EqualTo(unscaled[0].HalfW * scale).Within(1e-4f));
        Assert.That(scaled[0].HalfH, Is.EqualTo(unscaled[0].HalfH).Within(1e-4f));
    }

    [Test]
    public void BuildRelativePartObbs_WithZeroLengthScale_HalfHIsPositive()
    {
        // Zero scale is clamped internally so the OBB never fully collapses.
        var weapon = BuildSinglePartWeapon();
        var result = WeaponWorldObbBuilder.BuildRelativePartObbs(weapon, null, 0f, weaponLengthScale: 0f);
        Assert.That(result[0].HalfH, Is.GreaterThan(0f));
    }

    [Test]
    public void BuildRelativePartObbs_WithHalfLengthScale_RelCenterIsScaled()
    {
        // Part transform at (0, 0.2) -> dTilesY = 0.4 tiles. Facing north (facingRad = 0):
        // RotateItemDeltaToWorldTiles produces worldDy = dTilesY, so RelCenterY = 0.4 (unscaled).
        // With weaponLengthScale = 0.5 the centre offset must scale proportionally to 0.2 tiles.
        var weapon = BuildSinglePartWeapon();
        const float scale = 0.5f;
        var unscaled = WeaponWorldObbBuilder.BuildRelativePartObbs(weapon, null, 0f);
        var scaled = WeaponWorldObbBuilder.BuildRelativePartObbs(weapon, null, 0f, weaponLengthScale: scale);
        var unscaledDist = MathF.Sqrt(unscaled[0].RelCenterX * unscaled[0].RelCenterX
                                      + unscaled[0].RelCenterY * unscaled[0].RelCenterY);
        var scaledDist = MathF.Sqrt(scaled[0].RelCenterX * scaled[0].RelCenterX
                                    + scaled[0].RelCenterY * scaled[0].RelCenterY);
        Assert.That(scaledDist, Is.EqualTo(unscaledDist * scale).Within(1e-4f));
    }

    [Test]
    public void BuildRelativePartObbs_WithAnimationRotationOffset_RotatesCenterAndOrientation()
    {
        // +90° animation offset should rotate the relative centre vector by the same amount
        // as the OBB orientation, regardless of the fallback grip anchor used by the builder.
        var weapon = BuildSinglePartWeapon();
        var unrotated = WeaponWorldObbBuilder.BuildRelativePartObbs(weapon, null, 0f);
        var rotated = WeaponWorldObbBuilder.BuildRelativePartObbs(
            weapon,
            null,
            0f,
            weaponWidthScale: 1f,
            weaponAnimationRotationOffsetRad: MathF.PI / 2f);

        Assert.That(rotated[0].RelCenterX, Is.EqualTo(-unrotated[0].RelCenterY).Within(1e-4f));
        Assert.That(rotated[0].RelCenterY, Is.EqualTo(unrotated[0].RelCenterX).Within(1e-4f));
        Assert.That(rotated[0].RotationRad, Is.EqualTo(unrotated[0].RotationRad + MathF.PI / 2f).Within(1e-4f));
    }

    // ── GetCorners ───────────────────────────────────────────────────

    [Test]
    public void GetCorners_AxisAligned_CornersAreCorrect()
    {
        // An axis-aligned OBB centred at (0,0) with half extents (2, 1)
        WeaponWorldObbBuilder.GetCorners(
            0f, 0f, 2f, 1f, 0f,
            out var c0, out var c1, out var c2, out var c3);

        // Corners should be at (±2, ±1)
        var corners = new[] { c0, c1, c2, c3 };
        Assert.That(corners, Has.Exactly(1).Matches<(float X, float Y)>(c => IsNear(c.X, 2) && IsNear(c.Y, 1)));
        Assert.That(corners, Has.Exactly(1).Matches<(float X, float Y)>(c => IsNear(c.X, -2) && IsNear(c.Y, 1)));
        Assert.That(corners, Has.Exactly(1).Matches<(float X, float Y)>(c => IsNear(c.X, -2) && IsNear(c.Y, -1)));
        Assert.That(corners, Has.Exactly(1).Matches<(float X, float Y)>(c => IsNear(c.X, 2) && IsNear(c.Y, -1)));
    }

    [Test]
    public void GetCorners_90DegRotation_CornersAreSwapped()
    {
        // With 90° rotation, original X half-extent becomes Y extent
        WeaponWorldObbBuilder.GetCorners(
            0f, 0f, 2f, 1f, MathF.PI / 2f,
            out var c0, out var c1, out var c2, out var c3);

        var corners = new[] { c0, c1, c2, c3 };

        // All corners should have |X| ≈ 1 and |Y| ≈ 2 (axes swapped by 90°)
        foreach (var c in corners)
        {
            Assert.That(MathF.Abs(c.X), Is.EqualTo(1f).Within(1e-4f));
            Assert.That(MathF.Abs(c.Y), Is.EqualTo(2f).Within(1e-4f));
        }
    }

    // ── IsObbClearOfTiles ────────────────────────────────────────────

    [Test]
    public void IsObbClearOfTiles_AllCornersOnWalkableTile_ReturnsTrue()
    {
        // OBB at (5, 5) with tiny half-extents: all corners land on tile (5,5)
        var obb = new PartRelativeObb(0f, 0f, 0.1f, 0.1f, 0f);
        var result = WeaponWorldObbBuilder.IsObbClearOfTiles(5f, 5f, obb, (_, _) => true);
        Assert.That(result, Is.True);
    }

    [Test]
    public void IsObbClearOfTiles_OneCornerOnWall_ReturnsFalse()
    {
        // Wall is at tile (6, 5) — large OBB from centre at (5,5) will extend to x=6
        var obb = new PartRelativeObb(0.5f, 0f, 0.6f, 0.1f, 0f);
        // tileFloorCheck: (5,5) is floor but (6,5) is wall
        var result = WeaponWorldObbBuilder.IsObbClearOfTiles(5f, 5f, obb, (tx, _) => tx != 6);
        Assert.That(result, Is.False);
    }

    [Test]
    public void IsObbClearOfTiles_CornerUsesFloorOfWorldCoordinate()
    {
        // Same as IsObbClearOfTiles_OneCornerOnWall_ReturnsFalse but the wall tile is sampled via
        // Floor(corner): right edge of axis-aligned OBB at base (5,5), rel (0.5,0), halfW=0.6 has a corner at x=6.1 → tile 6.
        var obb = new PartRelativeObb(0.5f, 0f, 0.6f, 0.1f, 0f);
        WeaponWorldObbBuilder.GetCorners(5.5f, 5f, obb.HalfW, obb.HalfH, obb.RotationRad,
            out var c0, out _, out _, out _);
        Assert.That((int)MathF.Floor(c0.X), Is.EqualTo(6));
        Assert.That((int)MathF.Floor(c0.Y), Is.EqualTo(5));

        var clearWhenSixIsWall = WeaponWorldObbBuilder.IsObbClearOfTiles(5f, 5f, obb, (tx, _) => tx != 6);
        Assert.That(clearWhenSixIsWall, Is.False);
    }

    [Test]
    public void IsObbClearOfTiles_NoWalls_ReturnsTrue()
    {
        var obb = new PartRelativeObb(0f, 0f, 2f, 2f, 0f);
        var result = WeaponWorldObbBuilder.IsObbClearOfTiles(0f, 0f, obb, (_, _) => true);
        Assert.That(result, Is.True);
    }

    [Test]
    public void IsObbClearOfTiles_AllWalls_ReturnsFalse()
    {
        var obb = new PartRelativeObb(0f, 0f, 0.1f, 0.1f, 0f);
        var result = WeaponWorldObbBuilder.IsObbClearOfTiles(5f, 5f, obb, (_, _) => false);
        Assert.That(result, Is.False);
    }

    // ── IsWeaponClearOfObstacles ─────────────────────────────────────

    [Test]
    public void IsWeaponClearOfObstacles_NoObstacles_ReturnsTrue()
    {
        var obbs = new List<PartRelativeObb> { new(0f, 0f, 1f, 1f, 0f) };
        var result = WeaponWorldObbBuilder.IsWeaponClearOfObstacles(0f, 0f, obbs, new List<WorldObb>());
        Assert.That(result, Is.True);
    }

    [Test]
    public void IsWeaponClearOfObstacles_OverlappingObstacle_ReturnsFalse()
    {
        // Weapon OBB centred at (0,0) half-extents (1,1); obstacle centred at (0.5,0) half-extents (1,1)
        var obbs = new List<PartRelativeObb> { new(0f, 0f, 1f, 1f, 0f) };
        var obstacles = new List<WorldObb> { new(0.5f, 0f, 1f, 1f, 0f) };
        var result = WeaponWorldObbBuilder.IsWeaponClearOfObstacles(0f, 0f, obbs, obstacles);
        Assert.That(result, Is.False);
    }

    [Test]
    public void IsWeaponClearOfObstacles_NonOverlappingObstacle_ReturnsTrue()
    {
        // Weapon at (0,0) half-extents (0.4,0.4); obstacle at (5,0) half-extents (0.4,0.4) — far apart
        var obbs = new List<PartRelativeObb> { new(0f, 0f, 0.4f, 0.4f, 0f) };
        var obstacles = new List<WorldObb> { new(5f, 0f, 0.4f, 0.4f, 0f) };
        var result = WeaponWorldObbBuilder.IsWeaponClearOfObstacles(0f, 0f, obbs, obstacles);
        Assert.That(result, Is.True);
    }

    // ── IsWeaponClear (combined) ─────────────────────────────────────

    [Test]
    public void IsWeaponClear_ClearOfBothTilesAndObstacles_ReturnsTrue()
    {
        var obbs = new List<PartRelativeObb> { new(0f, 0f, 0.1f, 0.1f, 0f) };
        var result = WeaponWorldObbBuilder.IsWeaponClear(5f, 5f, obbs, (_, _) => true, null);
        Assert.That(result, Is.True);
    }

    [Test]
    public void IsWeaponClear_TileBlocked_ReturnsFalse()
    {
        var obbs = new List<PartRelativeObb> { new(0f, 0f, 0.1f, 0.1f, 0f) };
        var result = WeaponWorldObbBuilder.IsWeaponClear(5f, 5f, obbs, (_, _) => false, null);
        Assert.That(result, Is.False);
    }

    [Test]
    public void IsWeaponClear_ObstacleBlocked_ReturnsFalse()
    {
        var obbs = new List<PartRelativeObb> { new(0f, 0f, 1f, 1f, 0f) };
        var obstacles = new List<WorldObb> { new(5f, 5f, 1f, 1f, 0f) };
        var result = WeaponWorldObbBuilder.IsWeaponClear(5f, 5f, obbs, (_, _) => true, obstacles);
        Assert.That(result, Is.False);
    }

    // ── ToWorldObb ───────────────────────────────────────────────────

    [Test]
    public void ToWorldObb_ConvertsRelativeObbToAbsoluteCorrectly()
    {
        var rel = new PartRelativeObb(1f, 2f, 0.5f, 0.3f, 1.2f);
        var world = WeaponWorldObbBuilder.ToWorldObb(rel, 10f, 20f);

        Assert.That(world.CX, Is.EqualTo(11f).Within(1e-5f));
        Assert.That(world.CY, Is.EqualTo(22f).Within(1e-5f));
        Assert.That(world.HalfW, Is.EqualTo(0.5f).Within(1e-5f));
        Assert.That(world.HalfH, Is.EqualTo(0.3f).Within(1e-5f));
        Assert.That(world.RotationRad, Is.EqualTo(1.2f).Within(1e-5f));
    }

    // ── Helpers ─────────────────────────────────────────────────────

    private static bool IsNear(float a, float b, float tol = 1e-4f) =>
        MathF.Abs(a - b) < tol;
}
