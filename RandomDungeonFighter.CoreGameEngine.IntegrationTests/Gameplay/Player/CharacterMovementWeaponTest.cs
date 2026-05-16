using System.Collections.Generic;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Gameplay.Player;

/// <summary>
/// Tests for <see cref="CharacterMovement.Step(SegmentWorld, in InputState, float, float, float, IReadOnlyList{PartRelativeObb}, IReadOnlyList{WorldObb}?)"/>.
/// Verifies that weapon OBBs restrict player movement into walls while leaving
/// the unarmed path unrestricted.
/// </summary>
[TestFixture]
internal sealed class CharacterMovementWeaponTest
{
    // ── Helpers ─────────────────────────────────────────────────────

    private sealed class TestEntity : WorldEntity { }

    /// <summary>
    /// Builds a 10×10 DensityMap that is fully open (floor).
    /// </summary>
    private static DensityMap BuildOpenMap()
    {
        return new DensityMap(10, 10); // density defaults to 0 = floor
    }

    /// <summary>
    /// Builds a 10×10 DensityMap with a wall on the right column (x=9).
    /// </summary>
    private static DensityMap BuildMapWithRightWall()
    {
        var map = new DensityMap(10, 10);
        for (var y = 0; y < 10; y++)
            map.At(9, y) = 1f;
        return map;
    }

    private static SegmentWorld BuildWorld(DensityMap map, float x, float y)
    {
        var player = new TestEntity { X = x, Y = y, CollisionRadius = 0.3f };
        return new SegmentWorld(map, player);
    }

    // ── Unarmed Step (no weapon OBBs) ───────────────────────────────

    [Test]
    public void Step_NoWeaponObbs_MovesForward()
    {
        var world = BuildWorld(BuildOpenMap(), 3f, 3f);
        // Facing north (0 rad) — Up moves forward (-Y in tile coords)
        var input = new InputState(Up: true, Down: false, Left: false, Right: false);
        CharacterMovement.Step(world, input, 0f, 2f, 0.5f);

        // Moved 1 tile forward
        Assert.That(world.Player.Y, Is.LessThan(3f));
    }

    [Test]
    public void Step_NoInput_PlayerDoesNotMove()
    {
        var world = BuildWorld(BuildOpenMap(), 5f, 5f);
        var input = InputState.None;
        CharacterMovement.Step(world, input, 0f, 2f, 1f);

        Assert.That(world.Player.X, Is.EqualTo(5f).Within(1e-4f));
        Assert.That(world.Player.Y, Is.EqualTo(5f).Within(1e-4f));
    }

    // ── Weapon-aware Step ────────────────────────────────────────────

    [Test]
    public void Step_WithWeaponObbs_EmptyList_DelegatesToOriginalStep()
    {
        var world = BuildWorld(BuildOpenMap(), 3f, 3f);
        var input = new InputState(Up: true, Down: false, Left: false, Right: false);
        CharacterMovement.Step(world, input, 0f, 2f, 0.5f, new List<PartRelativeObb>());

        // Same movement as no-weapon path
        Assert.That(world.Player.Y, Is.LessThan(3f));
    }

    [Test]
    public void Step_WithWeaponObbs_NoInput_PlayerDoesNotMove()
    {
        var world = BuildWorld(BuildOpenMap(), 5f, 5f);
        var weaponObbs = new List<PartRelativeObb> { new(0f, 0f, 0.1f, 0.1f, 0f) };
        CharacterMovement.Step(world, InputState.None, 0f, 2f, 1f, weaponObbs);

        Assert.That(world.Player.X, Is.EqualTo(5f).Within(1e-4f));
        Assert.That(world.Player.Y, Is.EqualTo(5f).Within(1e-4f));
    }

    [Test]
    public void Step_WeaponProtrudesIntoWall_MovementBlocked()
    {
        // Player at x=5, facing east (PI/2), pressing Up (forward = +X).
        // Speed=2, deltaSeconds=0.5 → step=1.0, candidate position x=6.
        // OBB relCenterX=1.5 → absolute weapon centre at x=7.5.
        // hw=0.05 (thin; local X), hh=1.5 (long; local Y).
        // With rot=PI/2: hh maps onto world-X via bx=-sin(PI/2)*hh = -1.5
        // → corners at x = 7.5 ± 1.5 → max x = 9.0 → tile 9 = wall.
        var world = BuildWorld(BuildMapWithRightWall(), 5f, 4f);
        const float FacingEast = System.MathF.PI / 2f;
        var input = new InputState(Up: true, Down: false, Left: false, Right: false);
        var weaponObbs = new List<PartRelativeObb> { new(1.5f, 0f, 0.05f, 1.5f, FacingEast) };
        CharacterMovement.Step(world, input, FacingEast, 2f, 0.5f, weaponObbs);

        // Player should remain at x=5 (blocked by weapon reaching wall)
        Assert.That(world.Player.X, Is.EqualTo(5f).Within(1e-4f));
    }

    [Test]
    public void Step_ShortWeaponClearOfWall_MovesNormally()
    {
        // Player at x=2, short weapon (tip at 2+0.3=2.3) — not near the wall at x=9.
        var world = BuildWorld(BuildMapWithRightWall(), 2f, 4f);
        const float FacingEast = System.MathF.PI / 2f;
        var input = new InputState(Up: true, Down: false, Left: false, Right: false);
        var weaponObbs = new List<PartRelativeObb> { new(0.15f, 0f, 0.15f, 0.05f, FacingEast) };
        CharacterMovement.Step(world, input, FacingEast, 2f, 0.5f, weaponObbs);

        Assert.That(world.Player.X, Is.GreaterThan(2f));
    }

    [Test]
    public void Step_NullWorldThrows()
    {
        var weaponObbs = new List<PartRelativeObb>();
        Assert.Throws<System.ArgumentNullException>(() =>
        {
            var input = InputState.None;
            CharacterMovement.Step(null!, input, 0f, 1f, 1f, weaponObbs);
        });
    }
}
