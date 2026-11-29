using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Spatial;

public sealed class UniformSegmentVolume(SegmentAddress address, int size, SegmentTileKind kind) : ISegmentVolume
{
    public SegmentAddress Address { get; } = address != SegmentAddress.Invalid
        ? address : throw new ArgumentException("Invalid segment.", nameof(address));
    public int Size { get; } = size > 0 ? size : throw new ArgumentOutOfRangeException(nameof(size));

    public SegmentTileKind GetKind(int x, int y, int z)
    {
        if ((uint)x >= (uint)Size || (uint)y >= (uint)Size || (uint)z >= (uint)Size)
            throw new ArgumentOutOfRangeException(nameof(x), "Voxel must be inside the segment.");
        return kind;
    }

    public DefinitionId? GetSolidMaterial(int x, int y, int z)
    {
        GetKind(x, y, z);
        return null;
    }
}
