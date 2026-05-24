using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay.Session;

/// <summary>
/// Absolute voxel coordinates for underground session features (doors, stairs, mining).
/// </summary>
public static class GameSessionDigCoordsPolicy
{
    public static (long AbsX, long AbsY, long AbsZ) GetPlayerVoxelCoords(
        SegmentAddress seg,
        float playerX,
        float playerY,
        double zSliceZ,
        int segmentSizeTiles)
    {
        var px = (int)MathF.Floor(playerX);
        var py = (int)MathF.Floor(playerY);
        return (
            seg.SegX * segmentSizeTiles + px,
            seg.SegY * segmentSizeTiles + py,
            (long)Math.Round(zSliceZ * segmentSizeTiles));
    }

    public static (float AbsXf, float AbsYf, long AbsZ) GetPlayerVoxelCoordsFloat(
        SegmentAddress seg,
        float playerX,
        float playerY,
        double zSliceZ,
        int segmentSizeTiles)
    {
        var (_, _, absZ) = GetPlayerVoxelCoords(seg, playerX, playerY, zSliceZ, segmentSizeTiles);
        return (
            (float)(seg.SegX * segmentSizeTiles + playerX),
            (float)(seg.SegY * segmentSizeTiles + playerY),
            absZ);
    }

    public static (long AbsX, long AbsY) GetFacingVoxelCoords(
        long playerAbsX,
        long playerAbsY,
        float facingAngle)
    {
        var facingTileX = playerAbsX + (long)MathF.Round(MathF.Sin(facingAngle));
        var facingTileY = playerAbsY + (long)MathF.Round(-MathF.Cos(facingAngle));
        return (facingTileX, facingTileY);
    }
}
