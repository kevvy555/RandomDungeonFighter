using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;

using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
namespace RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
public static class CharacterMovement
{
    /// <summary>
    /// Moves the player based on facing angle. W/S = forward/back along facing,
    /// Q/E = strafe perpendicular. Left/Right/Up/Down still feed the legacy
    /// dx/dy path so menus and non-dungeon scenes keep working.
    /// </summary>
    public static void Step(SegmentWorld world, in InputState input, float facingAngle, float speedTilesPerSecond, float deltaSeconds)
    {
        if (world is null)
            throw new ArgumentNullException(nameof(world));

        var dx = 0f;
        var dy = 0f;

        // Forward / backward along facing direction
        // FacingAngle: 0 = up (-Y on screen), clockwise
        var forwardX = MathF.Sin(facingAngle);
        var forwardY = -MathF.Cos(facingAngle);
        var rightX = MathF.Cos(facingAngle);   // perpendicular right
        var rightY = MathF.Sin(facingAngle);

        if (input.Up) { dx += forwardX; dy += forwardY; }
        if (input.Down) { dx -= forwardX; dy -= forwardY; }
        if (input.StrafeLeft) { dx -= rightX; dy -= rightY; }
        if (input.StrafeRight) { dx += rightX; dy += rightY; }

        if (dx == 0 && dy == 0)
            return;

        var len = MathF.Sqrt((dx * dx) + (dy * dy));
        if (len <= 0)
            return;

        dx /= len;
        dy /= len;

        var step = speedTilesPerSecond * deltaSeconds;
        world.MoveWithSlide(dx * step, dy * step);
    }

    /// <summary>
    /// Weapon-aware overload: enforces per-part weapon OBB clearance against tile walls
    /// and optional entity <paramref name="obstacleObbs"/> during movement.
    /// When <paramref name="weaponObbs"/> is empty the call is equivalent to
    /// <see cref="Step(SegmentWorld, in InputState, float, float, float)"/>.
    /// </summary>
    public static void Step(
        SegmentWorld world,
        in InputState input,
        float facingAngle,
        float speedTilesPerSecond,
        float deltaSeconds,
        IReadOnlyList<PartRelativeObb> weaponObbs,
        IReadOnlyList<WorldObb>? obstacleObbs = null)
    {
        if (world is null)
            throw new ArgumentNullException(nameof(world));

        if (weaponObbs is null || weaponObbs.Count == 0)
        {
            Step(world, input, facingAngle, speedTilesPerSecond, deltaSeconds);
            return;
        }

        var dx = 0f;
        var dy = 0f;

        var forwardX = MathF.Sin(facingAngle);
        var forwardY = -MathF.Cos(facingAngle);
        var rightX = MathF.Cos(facingAngle);
        var rightY = MathF.Sin(facingAngle);

        if (input.Up) { dx += forwardX; dy += forwardY; }
        if (input.Down) { dx -= forwardX; dy -= forwardY; }
        if (input.StrafeLeft) { dx -= rightX; dy -= rightY; }
        if (input.StrafeRight) { dx += rightX; dy += rightY; }

        if (dx == 0 && dy == 0)
            return;

        var len = MathF.Sqrt((dx * dx) + (dy * dy));
        if (len <= 0)
            return;

        dx /= len;
        dy /= len;

        var step = speedTilesPerSecond * deltaSeconds;
        world.MoveWithWeaponSlide(dx * step, dy * step, weaponObbs, obstacleObbs);
    }

    /// <summary>Legacy overload for non-dungeon movement (menus, space mode etc.).</summary>
    public static void Step(SegmentWorld world, in InputState input, float speedTilesPerSecond, float deltaSeconds)
    {
        if (world is null)
            throw new ArgumentNullException(nameof(world));

        var dx = 0f;
        var dy = 0f;

        if (input.Left) dx -= 1;
        if (input.Right) dx += 1;
        if (input.Up) dy -= 1;
        if (input.Down) dy += 1;

        if (dx == 0 && dy == 0)
            return;

        var len = MathF.Sqrt((dx * dx) + (dy * dy));
        if (len <= 0)
            return;

        dx /= len;
        dy /= len;

        var step = speedTilesPerSecond * deltaSeconds;
        world.MoveWithSlide(dx * step, dy * step);
    }
}
