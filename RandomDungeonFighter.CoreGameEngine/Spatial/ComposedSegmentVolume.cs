using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Spatial;

/// <summary>Region provider views in most-specific-first order. No voxel array is allocated.</summary>
public sealed class ComposedSegmentVolume(SegmentAddress address, int size,
    IReadOnlyList<(Region Region, ISegmentVolume Volume)> layers) : ISegmentVolume
{
    public SegmentAddress Address { get; } = address;
    public int Size { get; } = size;

    public SegmentTileKind GetKind(int x, int y, int z)
        => FindLayer(x, y, z)?.GetKind(x, y, z) ?? SegmentTileKind.Space;

    public VoxelTileType GetTileType(int x, int y, int z)
        => FindLayer(x, y, z)?.GetTileType(x, y, z) ?? VoxelTileType.OutsideSphere;

    public DefinitionId? GetSolidMaterial(int x, int y, int z)
        => FindLayer(x, y, z)?.GetSolidMaterial(x, y, z);

    private ISegmentVolume? FindLayer(int x, int y, int z)
    {
        if ((uint)x >= (uint)Size || (uint)y >= (uint)Size || (uint)z >= (uint)Size)
            throw new ArgumentOutOfRangeException(nameof(x), "Voxel must be inside the segment.");

        foreach (var layer in layers)
        {
            var covered = true;
            for (Region? region = layer.Region; region is not null; region = region.Parent)
            {
                if (!Contains(region.Shape, x, y, z))
                {
                    covered = false;
                    break;
                }
            }
            if (covered)
                return layer.Volume;
        }
        return null;
    }

    private bool Contains(IRegionShape shape, int x, int y, int z) => shape switch
    {
        SphereRegionShape sphere => sphere.ContainsVoxel(Address, Size, x, y, z),
        AabbRegionShape box => box.Overlaps(Address),
        _ => throw new NotSupportedException($"No volumetric coverage for {shape.GetType().Name}.")
    };
}
