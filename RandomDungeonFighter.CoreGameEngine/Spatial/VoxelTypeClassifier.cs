namespace RandomDungeonFighter.CoreGameEngine.Spatial;

/// <summary>One semantic interpretation of canonical voxel annotations, shared by old and new presentations.</summary>
public static class VoxelTypeClassifier
{
    public static VoxelTileType Classify(CelestialBodyState body, long x, long y, long z)
    {
        if (body.IsStairs(x, y, z)) return VoxelTileType.Stairs;
        if (body.IsShaft(x, y, z)) return VoxelTileType.Shaft;
        if (body.IsDoor(x, y, z)) return VoxelTileType.Door;
        if (body.IsJunction(x, y, z))
            return body.GetJunctionSubtype(x, y, z) switch
            {
                0 => VoxelTileType.JunctionCross,
                1 => VoxelTileType.JunctionT,
                2 => VoxelTileType.JunctionRight,
                3 => VoxelTileType.JunctionLeft,
                4 or 8 => VoxelTileType.JunctionStairs,
                5 => VoxelTileType.JunctionDeadEnd,
                6 => VoxelTileType.JunctionEntrance,
                7 => VoxelTileType.JunctionRoomStairs,
                _ => VoxelTileType.Corridor
            };
        if (body.IsCorridor(x, y, z)) return VoxelTileType.Corridor;
        if (body.IsRoom(x, y, z)) return VoxelTileType.Room;
        return body.IsDug(x, y, z) ? VoxelTileType.Floor : VoxelTileType.Rock;
    }
}
