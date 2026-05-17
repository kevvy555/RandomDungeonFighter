using System.Collections.Generic;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.World.Spatial;

/// <summary>
/// Tests for <see cref="SegmentWorld.TryMoveWithWeapon"/> and
/// <see cref="SegmentWorld.MoveWithWeaponSlide"/>, verifying that a weapon OBB
/// protruding into a wall tile prevents movement while the player body alone does not.
/// </summary>
[TestFixture]
internal sealed class SegmentWorldWeaponMovementTest
{
    // ── Helpers ─────────────────────────────────────────────────────

    private sealed class TestEntity : WorldEntity { }

    /// <summary>
    /// Builds a 10×10 DensityMap where all tiles are floor (density 0).
    /// </summary>
    private static DensityMap BuildOpenMap(int size = 10)
    {
        var map = new DensityMap(size, size);
        // Density defaults to 0 (floor) — no fills needed
        return map;
    }

    /// <summary>
    /// Builds a 10×10 DensityMap where the right column (x=9) is a wall.
    /// </summary>
    private static DensityMap BuildMapWithRightWall()
    {
        var map = new DensityMap(10, 10);
        for (var y = 0; y < 10; y++)
            map.At(9, y) = 1f; // solid wall
        return map;
    }

    /// <summary>
    /// Returns a PartRelativeObb list containing a single thin vertical OBB that
    /// extends <paramref name="reach"/> tiles forward (+X when facing east) of the player.
    /// </summary>
    private static IReadOnlyList<PartRelativeObb> BuildForwardReachObbs(float reach)
    {
        // OBB centred reach/2 tiles ahead, tiny height, thin width
        return new List<PartRelativeObb>
        {
            new(reach / 2f, 0f, reach / 2f, 0.05f, 0f)
        };
    }

    private static SegmentWorld BuildWorld(DensityMap map, float playerX, float playerY)
    {
        var player = new TestEntity { X = playerX, Y = playerY, CollisionRadius = 0.3f };
        return new SegmentWorld(map, player);
    }

    // ── TryMoveWithWeapon ─────────────────────────────────────────────

    [Test]
    public void TryMoveWithWeapon_EmptyObbs_MoveSucceedsLikeTryMove()
    {
        var world = BuildWorld(BuildOpenMap(), 4f, 4f);
        var result = world.TryMoveWithWeapon(1f, 0f, new List<PartRelativeObb>());
        Assert.That(result, Is.True);
        Assert.That(world.Player.X, Is.EqualTo(5f).Within(1e-4f));
    }

    [Test]
    public void TryMoveWithWeapon_PlayerBodyInWall_ReturnsFalse()
    {
        // Player body walks into the right wall at x=9
        var world = BuildWorld(BuildMapWithRightWall(), 8f, 4f);
        var result = world.TryMoveWithWeapon(1.5f, 0f, new List<PartRelativeObb>());
        Assert.That(result, Is.False);
        Assert.That(world.Player.X, Is.EqualTo(8f).Within(1e-4f));
    }

    [Test]
    public void TryMoveWithWeapon_WeaponProtrudesIntoWall_ReturnsFalse()
    {
        // Player at x=6, moving +0.5 to x=6.5.
        // Body at tile 6 is floor. Weapon OBB: relCenterX=1.5, halfW=1.5
        // → corner at 6.5 + 1.5 + 1.5 = 9.5 → floor(9.5) = tile 9 (wall).
        var world = BuildWorld(BuildMapWithRightWall(), 6f, 4f);
        var weaponObbs = new List<PartRelativeObb> { new(1.5f, 0f, 1.5f, 0.05f, 0f) };
        var result = world.TryMoveWithWeapon(0.5f, 0f, weaponObbs);
        Assert.That(result, Is.False);
    }

    [Test]
    public void TryMoveWithWeapon_WeaponClear_ReturnsTrue()
    {
        // Player at x=2, moving +0.5. Weapon reach 1 tile: tip at ~3.5 — clear of wall at x=9.
        var world = BuildWorld(BuildMapWithRightWall(), 2f, 4f);
        var weaponObbs = new List<PartRelativeObb> { new(0.5f, 0f, 0.5f, 0.05f, 0f) };
        var result = world.TryMoveWithWeapon(0.5f, 0f, weaponObbs);
        Assert.That(result, Is.True);
    }

    [Test]
    public void TryMoveWithWeapon_ZeroDelta_ReturnsFalse()
    {
        var world = BuildWorld(BuildOpenMap(), 4f, 4f);
        var weaponObbs = new List<PartRelativeObb> { new(0f, 0f, 0.1f, 0.1f, 0f) };
        var result = world.TryMoveWithWeapon(0f, 0f, weaponObbs);
        Assert.That(result, Is.False);
    }

    // ── MoveWithWeaponSlide ──────────────────────────────────────────

    [Test]
    public void MoveWithWeaponSlide_DiagonalWithWeaponBlockingX_SlidesAlongY()
    {
        // Player at (6, 4). Weapon extends far forward in +X hitting wall at x=9.
        // Moving diagonal (+X,+Y): X is blocked by weapon, Y should slide through.
        var world = BuildWorld(BuildMapWithRightWall(), 6f, 4f);
        var weaponObbs = new List<PartRelativeObb> { new(2f, 0f, 0.5f, 0.05f, 0f) };
        world.MoveWithWeaponSlide(0.5f, 0.5f, weaponObbs);

        // X should be unchanged (blocked), Y should have moved
        Assert.That(world.Player.X, Is.EqualTo(6f).Within(1e-4f));
        Assert.That(world.Player.Y, Is.EqualTo(4.5f).Within(1e-4f));
    }

    [Test]
    public void MoveWithWeaponSlide_NoObstacle_MovesFreely()
    {
        var world = BuildWorld(BuildOpenMap(), 2f, 2f);
        var weaponObbs = new List<PartRelativeObb> { new(0.1f, 0f, 0.1f, 0.05f, 0f) };
        world.MoveWithWeaponSlide(1f, 1f, weaponObbs);

        Assert.That(world.Player.X, Is.EqualTo(3f).Within(1e-4f));
        Assert.That(world.Player.Y, Is.EqualTo(3f).Within(1e-4f));
    }

    [Test]
    public void MoveWithWeaponSlide_BothAxesBlocked_PlayerDoesNotMove()
    {
        // Player at (6,6); weapon extends both +X and +Y into walls at x=9 and y=9.
        var map = BuildMapWithRightWall();
        for (var x = 0; x < 10; x++)
            map.At(x, 9) = 1f; // also wall at bottom row

        var world = BuildWorld(map, 6f, 6f);
        // Weapon extends 2 tiles in both directions
        var weaponObbs = new List<PartRelativeObb>
        {
            new(2f, 0f, 0.5f, 0.05f, 0f),  // +X reach
            new(0f, 2f, 0.05f, 0.5f, 0f)   // +Y reach
        };
        world.MoveWithWeaponSlide(0.5f, 0.5f, weaponObbs);

        Assert.That(world.Player.X, Is.EqualTo(6f).Within(1e-4f));
        Assert.That(world.Player.Y, Is.EqualTo(6f).Within(1e-4f));
    }

    [Test]
    public void MoveWithWeaponSlide_EmptyObbs_BehavesLikeNormalSlide()
    {
        var world = BuildWorld(BuildOpenMap(), 3f, 3f);
        world.MoveWithWeaponSlide(1f, 0f, new List<PartRelativeObb>());
        Assert.That(world.Player.X, Is.EqualTo(4f).Within(1e-4f));
        Assert.That(world.Player.Y, Is.EqualTo(3f).Within(1e-4f));
    }

    [Test]
    public void IsFloorTile_OpenMap_ReturnsTrueForInteriorAndFalseForWallColumn()
    {
        var world = BuildWorld(BuildMapWithRightWall(), 4f, 4f);
        Assert.That(world.IsFloorTile(4, 4), Is.True);
        Assert.That(world.IsFloorTile(9, 4), Is.False);
    }

    [Test]
    public void IsFloorTile_MatchesWeaponTileDelegateUsedByTryMoveWithWeapon()
    {
        var world = BuildWorld(BuildOpenMap(), 0f, 0f);
        var obb = new PartRelativeObb(0.5f, 0f, 0.6f, 0.1f, 0f);
        var clear = WeaponWorldObbBuilder.IsObbClearOfTiles(5f, 5f, obb, world.IsFloorTile);
        Assert.That(clear, Is.True);

        var walled = BuildWorld(BuildMapWithRightWall(), 6f, 4f);
        var weaponObbs = new List<PartRelativeObb> { new(1.5f, 0f, 1.5f, 0.05f, 0f) };
        var blocked = WeaponWorldObbBuilder.IsWeaponClear(6f, 4f, weaponObbs, walled.IsFloorTile);
        Assert.That(blocked, Is.False);
    }
}
