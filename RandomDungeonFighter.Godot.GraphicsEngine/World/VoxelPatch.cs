using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.Godot.GraphicsEngine.World;

/// <summary>Render-only grouping of voxels on the universal grid. Not a simulation segment.</summary>
public readonly record struct VoxelPatch(VoxelAddress Minimum)
{
    public const int Size = 8;
    public SpatialCoordinate Origin => new(Minimum.Segment, new LocalPosition(Minimum.X, Minimum.Y, Minimum.Z));

    public static VoxelPatch Containing(VoxelAddress voxel, int segmentSize)
    {
        if (segmentSize < Size || segmentSize % Size != 0)
            throw new ArgumentOutOfRangeException(nameof(segmentSize), "Segment size must be a multiple of patch size.");
        return new(new VoxelAddress(voxel.Segment, voxel.X / Size * Size,
            voxel.Y / Size * Size, voxel.Z / Size * Size));
    }

    public VoxelPatch Offset(int x, int y, int z, int segmentSize)
        => new(Minimum.Offset(x * Size, y * Size, z * Size, segmentSize));

    /// <summary>Nearest patches first, with a stable tie break and fixed maximum working set.</summary>
    public static IReadOnlyList<VoxelPatch> Around(SpatialCoordinate position, int segmentSize, int radius)
    {
        if (radius is < 0 or > 4) throw new ArgumentOutOfRangeException(nameof(radius));
        var center = Containing(VoxelAddress.FromPosition(position, segmentSize), segmentSize);
        var result = new List<(VoxelPatch Patch, int Distance)>();
        for (var z = -radius; z <= radius; z++)
        for (var y = -radius; y <= radius; y++)
        for (var x = -radius; x <= radius; x++)
            result.Add((center.Offset(x, y, z, segmentSize), x*x+y*y+z*z));
        return result.OrderBy(p => p.Distance).Select(p => p.Patch).ToArray();
    }

    /// <summary>Only the owning patch and face-adjacent patches can change after a single voxel edit.</summary>
    public static IReadOnlySet<VoxelPatch> Affected(VoxelAddress voxel, int segmentSize)
    {
        var result = new HashSet<VoxelPatch> { Containing(voxel, segmentSize) };
        foreach (var (x, y, z) in new[] { (1,0,0), (-1,0,0), (0,1,0), (0,-1,0), (0,0,1), (0,0,-1) })
            result.Add(Containing(voxel.Offset(x,y,z,segmentSize), segmentSize));
        return result;
    }
}
