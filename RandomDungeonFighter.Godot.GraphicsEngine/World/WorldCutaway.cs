using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.Godot.GraphicsEngine.World;

/// <summary>Render-only upper layer selection in canonical segment/local coordinates.</summary>
internal static class WorldCutaway
{
    public static bool Includes(VoxelAddress cell, (long Segment,int Local)? upperLayer)
        => upperLayer is not { } limit || cell.Segment.SegZ < limit.Segment ||
            cell.Segment.SegZ == limit.Segment && cell.Z <= limit.Local;

    public static bool Includes(SpatialCoordinate position, int size, (long Segment,int Local)? upperLayer)
        => upperLayer is null || Includes(VoxelAddress.FromPosition(position,size),upperLayer);
}
