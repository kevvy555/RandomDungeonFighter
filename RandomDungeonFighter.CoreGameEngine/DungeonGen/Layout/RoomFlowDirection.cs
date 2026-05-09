using System;

namespace RandomDungeonFighter.CoreGameEngine.DungeonGen.Layout;

/// <summary>
/// Provides a deterministic floor-flow direction for blood pooling within a room.
/// The angle is derived from a seeded hash of the room's position so that all
/// blood in the same room flows the same way, and the direction is stable across
/// save/load cycles.
/// </summary>
public static class RoomFlowDirection
{
    /// <summary>
    /// Returns the flow angle in radians for the room containing the given world position.
    /// The angle is deterministic for any given position + seed combination.
    /// </summary>
    /// <param name="worldX">World-space X (tiles).</param>
    /// <param name="worldY">World-space Y (tiles).</param>
    /// <param name="dungeonSeed">Dungeon-level seed for determinism across save/load.</param>
    public static float GetFlowAngle(float worldX, float worldY, int dungeonSeed)
    {
        var cellX = (int)MathF.Floor(worldX);
        var cellY = (int)MathF.Floor(worldY);
        var hash = HashCombine(HashCombine(dungeonSeed, cellX), cellY);
        return (float)((uint)hash % 62832u) / 10000f;
    }

    /// <summary>
    /// Returns a unit-length flow direction vector for the room at the given position.
    /// </summary>
    public static (float DirX, float DirY) GetFlowVector(float worldX, float worldY, int dungeonSeed)
    {
        var angle = GetFlowAngle(worldX, worldY, dungeonSeed);
        return (MathF.Cos(angle), MathF.Sin(angle));
    }

    private static int HashCombine(int h1, int h2)
    {
        unchecked
        {
            var h = h1 ^ (h2 * 397);
            h ^= h >> 16;
            h *= unchecked((int)0x85EBCA6B);
            h ^= h >> 13;
            h *= unchecked((int)0xC2B2AE35);
            h ^= h >> 16;
            return h;
        }
    }
}
