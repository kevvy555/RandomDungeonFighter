using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay.Session;

/// <summary>
/// Facing, facing-tile, movement probe, and surface grid helpers for <see cref="GameSessionController"/>.
/// </summary>
public static class GameSessionMovementPolicy
{
    public const float TwoPi = MathF.PI * 2f;

    /// <summary>
    /// Keeps a facing angle in [0, 2π).
    /// </summary>
    public static float NormalizeFacingAngle(float facingAngle)
        => ((facingAngle % TwoPi) + TwoPi) % TwoPi;

    /// <summary>
    /// Applies turn-left / turn-right input and returns the normalized facing angle.
    /// </summary>
    public static float UpdateFacing(
        float facingAngle,
        InputState input,
        float deltaSeconds,
        float turnSpeed)
    {
        if (input.TurnLeft)
            facingAngle -= turnSpeed * deltaSeconds;
        else if (input.TurnRight)
            facingAngle += turnSpeed * deltaSeconds;

        return NormalizeFacingAngle(facingAngle);
    }

    /// <summary>
    /// Tile in front of the player from position and facing.
    /// FacingAngle: 0 = up (-Y), clockwise.
    /// </summary>
    public static (int X, int Y) GetFacingTile(float playerX, float playerY, float facingAngle)
    {
        var x = (int)MathF.Floor(playerX);
        var y = (int)MathF.Floor(playerY);
        var dx = MathF.Sin(facingAngle);
        var dy = -MathF.Cos(facingAngle);
        return (x + (int)MathF.Round(dx), y + (int)MathF.Round(dy));
    }

    /// <summary>
    /// Normalized movement direction from cardinal input, or (0,0) when idle.
    /// </summary>
    public static (float Dx, float Dy) GetCardinalMovementDirection(InputState input)
    {
        var dx = 0f;
        var dy = 0f;
        if (input.Left) dx -= 1;
        if (input.Right) dx += 1;
        if (input.Up) dy -= 1;
        if (input.Down) dy += 1;
        if (dx == 0 && dy == 0)
            return (0, 0);

        var len = MathF.Sqrt(dx * dx + dy * dy);
        return (dx / len, dy / len);
    }

    /// <summary>
    /// Probe position slightly beyond the collision boundary in the movement direction.
    /// </summary>
    public static (float ProbeX, float ProbeY, int TileX, int TileY) ComputeMovementProbe(
        float playerX,
        float playerY,
        float collisionRadius,
        float dirX,
        float dirY,
        float probeBeyondRadius = 0.5f)
    {
        var probeX = playerX + dirX * (collisionRadius + probeBeyondRadius);
        var probeY = playerY + dirY * (collisionRadius + probeBeyondRadius);
        return (probeX, probeY, (int)MathF.Floor(probeX), (int)MathF.Floor(probeY));
    }

    /// <summary>
    /// Deterministic hash of an integer tile-grid coordinate pair.
    /// Returns 1 (grass) for ~14% of tiles, 0 (rock) otherwise.
    /// </summary>
    public static byte HashTileGrid(long gridX, long gridY)
    {
        unchecked
        {
            var h = (int)(gridX * 374761393L + gridY * 668265263L);
            h = (h ^ (h >> 13)) * 1103515245;
            h ^= h >> 16;
            return (byte)((h & 0x7FFFFFFF) % 7 == 0 ? 1 : 0);
        }
    }

    /// <summary>
    /// Fractional grid offset within one tile for smooth sub-tile positioning on the surface.
    /// </summary>
    public static (float FracPhi, float FracTheta) ComputeSurfaceFractionalOffsets(
        double unwrappedPhi,
        double unwrappedTheta,
        double angStep)
    {
        var fracPhi = (float)((unwrappedPhi / angStep) - Math.Floor(unwrappedPhi / angStep));
        var fracTheta = (float)((unwrappedTheta / angStep) - Math.Floor(unwrappedTheta / angStep));
        return (fracPhi, fracTheta);
    }
}
