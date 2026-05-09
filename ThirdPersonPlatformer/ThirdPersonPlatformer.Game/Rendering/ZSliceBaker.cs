using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;

namespace ThirdPersonPlatformer.Rendering;

/// <summary>
/// Converts a <see cref="CelestialBodyState"/> Z-slice into a <see cref="DensityMap"/>.
/// </summary>
public static class ZSliceBaker
{
    public static void Bake(
        SphereRegionShape sphere,
        CelestialBodyState digState,
        long segX, long segY,
        long absZ, int segSize,
        DensityMap map)
    {
        var size = map.Width;
        var tileSize = 1.0 / size;
        var radiusSq = sphere.Radius * sphere.Radius;
        var worldZ = absZ / (double)segSize;
        var dz = worldZ - sphere.CenterZ;
        var xyRadiusSq = radiusSq - (dz * dz);

        for (var y = 0; y < size; y++)
        for (var x = 0; x < size; x++)
        {
            var tileWorldX = segX + (x + 0.5) * tileSize;
            var tileWorldY = segY + (y + 0.5) * tileSize;
            var dx = tileWorldX - sphere.CenterX;
            var dy = tileWorldY - sphere.CenterY;
            var insideSphere = xyRadiusSq > 0 && (dx * dx + dy * dy) <= xyRadiusSq;

            if (!insideSphere)
            {
                map.At(x, y) = 1f;
                map.AtType(x, y) = (byte)VoxelTileType.OutsideSphere;
                map.AtDirection(x, y) = 255;
                map.AtMarker(x, y) = 0;
                map.AtStructureId(x, y) = -1;
                map.AtMaterialId(x, y) = default;
            }
            else
            {
                var ax = segX * size + x;
                var ay = segY * size + y;

                VoxelTileType tileType;
                if (digState.IsStairs(ax, ay, absZ))
                    tileType = VoxelTileType.Stairs;
                else if (digState.IsShaft(ax, ay, absZ))
                    tileType = VoxelTileType.Shaft;
                else if (digState.IsDoor(ax, ay, absZ))
                    tileType = VoxelTileType.Door;
                else if (digState.IsJunction(ax, ay, absZ))
                {
                    var subtype = digState.GetJunctionSubtype(ax, ay, absZ);
                    tileType = subtype switch
                    {
                        0 => VoxelTileType.JunctionCross,
                        1 => VoxelTileType.JunctionT,
                        2 => VoxelTileType.JunctionRight,
                        3 => VoxelTileType.JunctionLeft,
                        4 => VoxelTileType.JunctionStairs,
                        5 => VoxelTileType.JunctionDeadEnd,
                        6 => VoxelTileType.JunctionEntrance,
                        7 => VoxelTileType.JunctionRoomStairs,
                        8 => VoxelTileType.JunctionStairs,     // CorridorToStairsBottom
                        _ => VoxelTileType.Corridor,
                    };
                }
                else if (digState.IsCorridor(ax, ay, absZ))
                    tileType = VoxelTileType.Corridor;
                else if (digState.IsRoom(ax, ay, absZ))
                    tileType = VoxelTileType.Room;
                else if (digState.IsDug(ax, ay, absZ))
                    tileType = VoxelTileType.Floor;
                else
                    tileType = VoxelTileType.Rock;

                map.At(x, y) = tileType == VoxelTileType.Rock ? 1f : -1f;
                map.AtType(x, y) = (byte)tileType;
                map.AtDirection(x, y) = digState.GetDirection(ax, ay, absZ);
                map.AtMarker(x, y) = digState.GetMarker(ax, ay, absZ);
                map.AtStructureId(x, y) = digState.GetStructureId(ax, ay, absZ);
                map.AtMaterialId(x, y) = digState.GetMaterialId(ax, ay, absZ);
            }
        }
    }
}
