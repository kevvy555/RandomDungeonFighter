using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Spatial;

/// <summary>Read-only derived volume. Persistent changes belong to the canonical body state.</summary>
public interface ISegmentVolume : ISegmentContent
{
    SegmentAddress Address { get; }
    int Size { get; }
    SegmentTileKind GetKind(int x, int y, int z);
    DefinitionId? GetSolidMaterial(int x, int y, int z);
}
