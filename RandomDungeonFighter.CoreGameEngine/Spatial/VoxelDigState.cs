using System.Collections.Generic;

namespace RandomDungeonFighter.CoreGameEngine.Spatial;

/// <summary>
/// Sparse storage for dug-out voxel blocks within a single celestial body sphere.
/// Coordinates are absolute tile positions:
///   absX = segX * segmentSize + tileX,
///   absY = segY * segmentSize + tileY,
///   absZ = round(zSliceZ * segmentSize).
/// Only dug blocks are stored; the sphere equation defines the default solid state.
///
/// Surface digs are additionally keyed by (gridPhi, gridTheta) — the integer
/// tile-grid coordinates on the sphere. Near the poles many grid positions map
/// to the same Cartesian voxel, so the grid key keeps each screen tile
/// independently addressable while the 3D voxel set is used by underground mode.
/// </summary>
public sealed class VoxelDigState
{
    private readonly HashSet<(long X, long Y, long Z)> _dugVoxels = [];
    private readonly HashSet<(long GridPhi, long GridTheta)> _dugSurfaceGrid = [];
    private readonly HashSet<(long X, long Y, long Z)> _shaftVoxels = [];
    private readonly HashSet<(long X, long Y, long Z)> _stairsVoxels = [];

    /// <summary>Number of voxels that have been dug out.</summary>
    public int DugCount => _dugVoxels.Count;

    /// <summary>Number of unique surface grid cells that have been dug.</summary>
    public int SurfaceGridCount => _dugSurfaceGrid.Count;

    /// <summary>All dug voxel positions (for underground Z-slice rendering).</summary>
    public IReadOnlyCollection<(long X, long Y, long Z)> DugPositions => _dugVoxels;

    /// <summary>Returns true if the voxel at the given absolute tile coordinates has been dug out.</summary>
    public bool IsDug(long x, long y, long z) => _dugVoxels.Contains((x, y, z));

    /// <summary>Marks the voxel at the given absolute tile coordinates as dug out.</summary>
    public void SetDug(long x, long y, long z) => _dugVoxels.Add((x, y, z));

    /// <summary>Removes a voxel from the dug set, reverting it to solid rock. Does not affect stair or shaft sets.</summary>
    public void UndoDug(long x, long y, long z) => _dugVoxels.Remove((x, y, z));

    /// <summary>Returns true if the voxel is a vertical shaft tile (player can go up/down).</summary>
    public bool IsShaft(long x, long y, long z) => _shaftVoxels.Contains((x, y, z));

    /// <summary>Marks the voxel as a vertical shaft tile and also marks it as dug.</summary>
    public void SetShaft(long x, long y, long z)
    {
        _dugVoxels.Add((x, y, z));
        _shaftVoxels.Add((x, y, z));
    }

    /// <summary>Returns true if the voxel is a stair tile connecting two dungeon levels.</summary>
    public bool IsStairs(long x, long y, long z) => _stairsVoxels.Contains((x, y, z));

    /// <summary>Marks the voxel as a stair tile connecting two dungeon levels, and also marks it as dug.</summary>
    public void SetStairs(long x, long y, long z)
    {
        _dugVoxels.Add((x, y, z));
        _stairsVoxels.Add((x, y, z));
    }

    /// <summary>Returns true if the surface grid cell has been dug.</summary>
    public bool IsSurfaceDug(long gridPhi, long gridTheta) => _dugSurfaceGrid.Contains((gridPhi, gridTheta));

    /// <summary>Marks a surface grid cell as dug. Also marks the corresponding 3D voxel.</summary>
    public void SetSurfaceDug(long gridPhi, long gridTheta, long voxelX, long voxelY, long voxelZ)
    {
        _dugSurfaceGrid.Add((gridPhi, gridTheta));
        _dugVoxels.Add((voxelX, voxelY, voxelZ));
    }
}
