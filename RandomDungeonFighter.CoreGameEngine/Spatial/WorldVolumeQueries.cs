using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.Spatial;

/// <summary>Physical terrain queries shared by movement, picking, pathfinding and rendering.
/// Dynamic door panels and creatures are separate collision layers.</summary>
public sealed class WorldVolumeQueries
{
    private readonly Func<SegmentAddress, ISegmentVolume> _getVolume;
    public int SegmentSize { get; }

    public WorldVolumeQueries(int segmentSize, Func<SegmentAddress, ISegmentVolume> getVolume)
    {
        SegmentSize = segmentSize > 0 ? segmentSize : throw new ArgumentOutOfRangeException(nameof(segmentSize));
        _getVolume = getVolume ?? throw new ArgumentNullException(nameof(getVolume));
    }

    /// <summary>Resolves a physical entity's existing canonical position without changing it.
    /// Legacy projection-based entities must be converted by their owning migration story first.</summary>
    public bool TryGetEntityVoxel(WorldEntity entity, out VoxelAddress voxel)
    {
        ArgumentNullException.ThrowIfNull(entity);
        if (!entity.Position.IsValid)
        {
            voxel = default;
            return false;
        }
        voxel = VoxelAddress.FromPosition(entity.Position, SegmentSize);
        return true;
    }

    public SegmentTileKind GetKind(VoxelAddress voxel)
        => Volume(voxel).GetKind(voxel.X, voxel.Y, voxel.Z);

    public VoxelTileType GetTileType(VoxelAddress voxel)
        => Volume(voxel).GetTileType(voxel.X, voxel.Y, voxel.Z);

    /// <summary>Stairs, shafts and their annotated junctions permit deliberate vertical traversal.</summary>
    public bool IsVerticalConnector(VoxelAddress voxel) => GetTileType(voxel) is
        VoxelTileType.Stairs or VoxelTileType.Shaft or VoxelTileType.JunctionEntrance
        or VoxelTileType.JunctionStairs or VoxelTileType.JunctionRoomStairs;

    public DefinitionId? GetSolidMaterial(VoxelAddress voxel)
        => Volume(voxel).GetSolidMaterial(voxel.X, voxel.Y, voxel.Z);

    public bool IsSolid(VoxelAddress voxel) => GetKind(voxel) == SegmentTileKind.Rock;

    public bool IsSolid(SpatialCoordinate position)
        => IsSolid(VoxelAddress.FromPosition(position, SegmentSize));

    /// <summary>Tests all voxels overlapped by a half-open axis-aligned box in Core tile units.
    /// Exact contact with a solid face is not overlap. Does not test dynamic objects.</summary>
    public bool HasClearance(SpatialCoordinate minimum, double extentX, double extentY, double extentZ)
    {
        ValidateExtent(extentX); ValidateExtent(extentY); ValidateExtent(extentZ);
        var normalized = SpatialCoordinateMath.Normalize(minimum, SegmentSize);
        var first = VoxelAddress.FromPosition(normalized, SegmentSize);
        var maxX = LastOffset(normalized.Local.X, extentX, first.X);
        var maxY = LastOffset(normalized.Local.Y, extentY, first.Y);
        var maxZ = LastOffset(normalized.Local.Z, extentZ, first.Z);

        // Keep only one volume reference for the current run; the stream owns any longer-lived cache.
        ISegmentVolume? volume = null;
        for (var z = 0; z <= maxZ; z++)
        for (var y = 0; y <= maxY; y++)
        for (var x = 0; x <= maxX; x++)
        {
            var voxel = first.Offset(x, y, z, SegmentSize);
            if (volume is null || volume.Address != voxel.Segment)
                volume = Volume(voxel);
            if (volume.GetKind(voxel.X, voxel.Y, voxel.Z) == SegmentTileKind.Rock)
                return false;
        }
        return true;
    }

    /// <summary>Tests a point just in the supplied down direction, which can be radial.</summary>
    public bool HasSupport(SpatialCoordinate foot, double downX, double downY, double downZ,
        double probeDistance = 0.01)
    {
        ValidateExtent(probeDistance);
        var length = Math.Sqrt(downX * downX + downY * downY + downZ * downZ);
        if (!double.IsFinite(length) || length <= 0)
            throw new ArgumentException("Down direction must be finite and nonzero.");
        return IsSolid(SpatialCoordinateMath.Translate(foot, SegmentSize,
            downX / length * probeDistance, downY / length * probeDistance,
            downZ / length * probeDistance));
    }

    private ISegmentVolume Volume(VoxelAddress voxel)
    {
        var volume = _getVolume(voxel.Segment);
        if (volume.Address != voxel.Segment || volume.Size != SegmentSize)
            throw new InvalidOperationException("Volume does not match requested segment or session size.");
        return volume;
    }

    private static int LastOffset(float local, double extent, int first)
    {
        // Subtract the first integer cell before converting, keeping the offset small.
        var last = Math.Max(0, Math.Ceiling(local - first + extent) - 1);
        if (last >= int.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(extent));
        return (int)last;
    }

    private static void ValidateExtent(double extent)
    {
        if (!double.IsFinite(extent) || extent <= 0)
            throw new ArgumentOutOfRangeException(nameof(extent), "Extent must be finite and positive.");
    }
}
