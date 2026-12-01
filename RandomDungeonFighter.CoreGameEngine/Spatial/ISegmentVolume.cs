using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Spatial;

/// <summary>Read-only derived volume. Persistent changes belong to the canonical body state.</summary>
public interface ISegmentVolume : ISegmentContent
{
    SegmentAddress Address { get; }
    int Size { get; }
    SegmentTileKind GetKind(int x, int y, int z);
    DefinitionId? GetSolidMaterial(int x, int y, int z);

    /// <summary>Read-only structure identity for deterministic visual variation.</summary>
    int GetStructureId(int x,int y,int z)=>0;

    /// <summary>Geometry semantics; door panels remain dynamic objects, not baked solids.</summary>
    VoxelTileType GetTileType(int x, int y, int z) => GetKind(x, y, z) switch
    {
        SegmentTileKind.Rock => VoxelTileType.Rock,
        SegmentTileKind.Open => VoxelTileType.Floor,
        _ => VoxelTileType.OutsideSphere
    };
}
