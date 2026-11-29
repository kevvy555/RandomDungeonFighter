using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;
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

        var direction = ResolveFacingDirection(input, facingAngle);
        if (direction == Vector2.Zero) return;
        var step = speedTilesPerSecond * deltaSeconds;
        world.MoveWithSlide(direction.X * step, direction.Y * step);
    }

    /// <summary>Shared normalized movement intent; facing zero is -Y, clockwise positive.</summary>
    public static Vector2 ResolveFacingDirection(in InputState input, float facingAngle)
    {
        var forward = new Vector2(MathF.Sin(facingAngle), -MathF.Cos(facingAngle));
        var right = new Vector2(MathF.Cos(facingAngle), MathF.Sin(facingAngle));
        var direction = forward * ((input.Up ? 1 : 0) - (input.Down ? 1 : 0))
            + right * ((input.StrafeRight ? 1 : 0) - (input.StrafeLeft ? 1 : 0));
        return direction.LengthSquared() > 0 ? Vector2.Normalize(direction) : Vector2.Zero;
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
