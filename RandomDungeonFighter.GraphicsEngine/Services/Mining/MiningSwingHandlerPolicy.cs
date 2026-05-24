using System;
using Microsoft.Xna.Framework;
using RandomDungeonFighter.CoreGameEngine.Combat.Motion;
using RandomDungeonFighter.CoreGameEngine.Combat.Swing;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.Regions;

namespace RandomDungeonFighter.GraphicsEngine.Services.Mining;

/// <summary>
/// Pure mining swing helpers extracted from <see cref="Scenes.MiningSwingHandler"/>.
/// </summary>
public static class MiningSwingHandlerPolicy
{
    internal const float ChunkScatterBaseRadiusTiles = FloorDropScatterResolver.BaseRadiusTiles;
    internal const float ChunkScatterRadiusMinFactor = FloorDropScatterResolver.RadiusMinFactor;
    internal const float ChunkScatterRadiusMaxFactor = FloorDropScatterResolver.RadiusMaxFactor;
    internal const float ChunkScatterMaxRadiusTiles = FloorDropScatterResolver.MaxRadiusTiles;

    public static AttackId ResolveMiningAttackId(PlayerSwingKind selectedSwing) =>
        PlayerSwingCatalog.GetMiningAttackId(selectedSwing);

    public static VoxelErosionSide ResolveErosionSide(float playerAbsX, float playerAbsY, long voxelAbsX, long voxelAbsY)
    {
        var centerX = voxelAbsX + 0.5f;
        var centerY = voxelAbsY + 0.5f;
        var dx = playerAbsX - centerX;
        var dy = playerAbsY - centerY;
        return ResolveErosionSideFromVector(dx, dy);
    }

    public static VoxelErosionSide ResolveErosionSideFromVector(float dx, float dy)
    {
        var absDx = Math.Abs(dx);
        var absDy = Math.Abs(dy);
        if (absDx < 1e-5f && absDy < 1e-5f)
            return VoxelErosionSide.South;

        const float tan22_5 = 0.41421356f;
        const float tan67_5 = 2.41421356f;
        if (absDy <= absDx * tan22_5)
            return dx >= 0 ? VoxelErosionSide.East : VoxelErosionSide.West;
        if (absDy >= absDx * tan67_5)
            return dy >= 0 ? VoxelErosionSide.South : VoxelErosionSide.North;
        if (dx >= 0 && dy < 0) return VoxelErosionSide.NorthEast;
        if (dx >= 0 && dy >= 0) return VoxelErosionSide.SouthEast;
        if (dx < 0 && dy >= 0) return VoxelErosionSide.SouthWest;
        return VoxelErosionSide.NorthWest;
    }

    public static bool IsWalkableFloorTile(CelestialBodyState digState, long tileX, long tileY, long absZ) =>
        digState.IsDug(tileX, tileY, absZ)
        && !digState.IsStairs(tileX, tileY, absZ)
        && !digState.IsShaft(tileX, tileY, absZ);

    public static Vector2 ComputeChunkScatterPosition(
        Random rng,
        float playerAbsX,
        float playerAbsY,
        long absZ,
        CelestialBodyState digState,
        int? maxAttemptsOverride = null)
    {
        var (x, y) = FloorDropScatterResolver.ScatterAroundOrigin(
            rng,
            playerAbsX,
            playerAbsY,
            (wx, wy) =>
            {
                var tileX = (long)Math.Floor(wx);
                var tileY = (long)Math.Floor(wy);
                return IsWalkableFloorTile(digState, tileX, tileY, absZ);
            },
            maxAttemptsOverride);

        return new Vector2(x, y);
    }
}
