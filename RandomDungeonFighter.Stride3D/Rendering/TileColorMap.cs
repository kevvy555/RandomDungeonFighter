using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using Stride.Core.Mathematics;

namespace RandomDungeonFighter.Stride3D.Rendering;

/// <summary>
/// Provides consistent material colors for each <see cref="VoxelTileType"/>.
/// </summary>
public static class TileColorMap
{
    public static Color4 GetColor(VoxelTileType type) => type switch
    {
        VoxelTileType.Rock => new Color4(0.25f, 0.22f, 0.20f, 1f),
        VoxelTileType.Floor => new Color4(0.55f, 0.55f, 0.50f, 1f),
        VoxelTileType.Shaft => new Color4(0.30f, 0.60f, 0.80f, 1f),
        VoxelTileType.Stairs => new Color4(0.90f, 0.75f, 0.20f, 1f),
        VoxelTileType.Room => new Color4(0.65f, 0.50f, 0.35f, 1f),
        VoxelTileType.Corridor => new Color4(0.50f, 0.50f, 0.45f, 1f),
        VoxelTileType.Door => new Color4(0.60f, 0.35f, 0.15f, 1f),
        VoxelTileType.OutsideSphere => new Color4(0f, 0f, 0f, 0f),
        VoxelTileType.JunctionCross => new Color4(0.70f, 0.70f, 0.30f, 1f),
        VoxelTileType.JunctionT => new Color4(0.65f, 0.65f, 0.30f, 1f),
        VoxelTileType.JunctionRight => new Color4(0.60f, 0.60f, 0.30f, 1f),
        VoxelTileType.JunctionLeft => new Color4(0.55f, 0.55f, 0.30f, 1f),
        VoxelTileType.JunctionDeadEnd => new Color4(0.45f, 0.45f, 0.30f, 1f),
        VoxelTileType.JunctionEntrance => new Color4(0.80f, 0.80f, 0.40f, 1f),
        VoxelTileType.JunctionStairs => new Color4(0.75f, 0.75f, 0.35f, 1f),
        VoxelTileType.JunctionRoomStairs => new Color4(0.70f, 0.70f, 0.35f, 1f),
        _ => new Color4(1f, 0f, 1f, 1f),
    };
}
