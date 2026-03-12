using System.Collections.Generic;

namespace RandomDungeonFighter.CoreGameEngine.Spatial;

/// <summary>
/// Lightweight display info for a placed dungeon structure, keyed by structure ID.
/// </summary>
public sealed record StructureDisplayInfo(string Kind, IReadOnlyList<(string Label, string Value)> Properties);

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
    private readonly HashSet<(long GridPhi, long GridTheta)> _surfaceEntryGrid = [];
    private readonly List<(double Theta, double Phi, long AbsX, long AbsY, long AbsZ, int DungeonIndex)> _surfaceEntries = [];
    private readonly HashSet<(long X, long Y, long Z)> _shaftVoxels = [];
    private readonly HashSet<(long X, long Y, long Z)> _stairsVoxels = [];
    private readonly HashSet<(long X, long Y, long Z)> _roomVoxels = [];
    private readonly HashSet<(long X, long Y, long Z)> _corridorVoxels = [];
    private readonly HashSet<(long X, long Y, long Z)> _doorVoxels = [];
    private readonly Dictionary<(long X, long Y, long Z), byte> _junctionVoxels = [];
    private readonly Dictionary<(long X, long Y, long Z), byte> _voxelDirections = [];
    private readonly Dictionary<(long X, long Y, long Z), byte> _voxelMarkers = [];
    private readonly Dictionary<(long X, long Y, long Z), int> _voxelStructureIds = [];
    private readonly Dictionary<int, StructureDisplayInfo> _structureInfos = [];
    private readonly Dictionary<int, (long X, long Y, long Z)> _dungeonEntrances = [];
    private int _nextStructureId;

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

    /// <summary>Returns true if the voxel is a room tile.</summary>
    public bool IsRoom(long x, long y, long z) => _roomVoxels.Contains((x, y, z));

    /// <summary>Marks the voxel as a room tile and also marks it as dug.</summary>
    public void SetRoom(long x, long y, long z)
    {
        _dugVoxels.Add((x, y, z));
        _roomVoxels.Add((x, y, z));
    }

    /// <summary>Returns true if the voxel is a corridor tile.</summary>
    public bool IsCorridor(long x, long y, long z) => _corridorVoxels.Contains((x, y, z));

    /// <summary>Marks the voxel as a corridor tile and also marks it as dug.</summary>
    public void SetCorridor(long x, long y, long z)
    {
        _dugVoxels.Add((x, y, z));
        _corridorVoxels.Add((x, y, z));
    }

    /// <summary>Returns true if the voxel is a door tile.</summary>
    public bool IsDoor(long x, long y, long z) => _doorVoxels.Contains((x, y, z));

    /// <summary>Marks the voxel as a door tile and also marks it as dug.</summary>
    public void SetDoor(long x, long y, long z)
    {
        _dugVoxels.Add((x, y, z));
        _doorVoxels.Add((x, y, z));
    }

    /// <summary>Removes a door voxel, reverting it to undug rock. Also clears structure ID metadata.</summary>
    public void UnsetDoor(long x, long y, long z)
    {
        _doorVoxels.Remove((x, y, z));
        _dugVoxels.Remove((x, y, z));
        _voxelStructureIds.Remove((x, y, z));
    }

    /// <summary>Returns true if the voxel is a junction tile.</summary>
    public bool IsJunction(long x, long y, long z) => _junctionVoxels.ContainsKey((x, y, z));

    /// <summary>Returns the junction subtype byte (JunctionType ordinal), or 0 if not a junction.</summary>
    public byte GetJunctionSubtype(long x, long y, long z) => _junctionVoxels.TryGetValue((x, y, z), out var v) ? v : (byte)0;

    /// <summary>Marks the voxel as a junction tile with the given subtype and also marks it as dug.</summary>
    public void SetJunction(long x, long y, long z, byte subtype)
    {
        _dugVoxels.Add((x, y, z));
        _junctionVoxels[(x, y, z)] = subtype;
    }

    /// <summary>Returns the stored direction (CardinalDirection ordinal) for the voxel, or 255 if none.</summary>
    public byte GetDirection(long x, long y, long z) => _voxelDirections.TryGetValue((x, y, z), out var v) ? v : (byte)255;

    /// <summary>Sets the direction (CardinalDirection ordinal) for the voxel.</summary>
    public void SetDirection(long x, long y, long z, byte direction) => _voxelDirections[(x, y, z)] = direction;

    /// <summary>Returns the stored marker for the voxel: 0=none, 1=center, 2=input, 3=output.</summary>
    public byte GetMarker(long x, long y, long z) => _voxelMarkers.TryGetValue((x, y, z), out var v) ? v : (byte)0;

    /// <summary>Sets the marker for the voxel: 1=center, 2=input, 3=output.</summary>
    public void SetMarker(long x, long y, long z, byte marker) => _voxelMarkers[(x, y, z)] = marker;

    /// <summary>Returns the structure ID for the voxel, or -1 if none.</summary>
    public int GetStructureId(long x, long y, long z) => _voxelStructureIds.TryGetValue((x, y, z), out var v) ? v : -1;

    /// <summary>Sets the structure ID for the voxel.</summary>
    public void SetStructureId(long x, long y, long z, int structureId) => _voxelStructureIds[(x, y, z)] = structureId;

    /// <summary>Registers display info for a placed structure.</summary>
    public void RegisterStructure(int structureId, StructureDisplayInfo info) => _structureInfos[structureId] = info;

    /// <summary>Returns the display info for a structure, or null if not registered.</summary>
    public StructureDisplayInfo? GetStructureInfo(int structureId) => _structureInfos.TryGetValue(structureId, out var v) ? v : null;

    /// <summary>Allocates and returns the next globally unique structure ID.</summary>
    public int NextStructureId() => _nextStructureId++;

    /// <summary>
    /// Finds the first stairs voxel at the given absolute Z level.
    /// Returns the (X, Y) absolute tile coordinates, or null if no stairs exist at that Z.
    /// </summary>
    public (long X, long Y)? FindFirstStairsAtZ(long absZ)
    {
        foreach (var (x, y, z) in _stairsVoxels)
        {
            if (z == absZ)
                return (x, y);
        }
        return null;
    }

    /// <summary>
    /// Finds the DungeonEntranceStairs junction tile (subtype 6) nearest to the given
    /// absolute (X, Y) surface position. Returns null if no such junction exists.
    /// </summary>
    public (long X, long Y, long Z)? FindEntranceJunctionNear(long absX, long absY)
    {
        const byte EntranceSubtype = 6; // JunctionType.DungeonEntranceStairs ordinal
        (long X, long Y, long Z)? best = null;
        var bestDist = long.MaxValue;
        foreach (var ((x, y, z), subtype) in _junctionVoxels)
        {
            if (subtype != EntranceSubtype) continue;
            var dx = x - absX;
            var dy = y - absY;
            var dist = dx * dx + dy * dy;
            if (dist < bestDist)
            {
                bestDist = dist;
                best = (x, y, z);
            }
        }
        return best;
    }

    /// <summary>Stores the confirmed underground entrance junction position for a dungeon.</summary>
    public void SetDungeonEntrance(int dungeonIndex, long x, long y, long z)
        => _dungeonEntrances[dungeonIndex] = (x, y, z);

    /// <summary>Returns the underground entrance position for a dungeon, or null if not stored.</summary>
    public (long X, long Y, long Z)? GetDungeonEntrance(int dungeonIndex)
        => _dungeonEntrances.TryGetValue(dungeonIndex, out var v) ? v : null;

    /// <summary>Returns true if the surface grid cell has been dug.</summary>
    public bool IsSurfaceDug(long gridPhi, long gridTheta) => _dugSurfaceGrid.Contains((gridPhi, gridTheta));

    /// <summary>Marks a surface grid cell as dug. Also marks the corresponding 3D voxel.</summary>
    public void SetSurfaceDug(long gridPhi, long gridTheta, long voxelX, long voxelY, long voxelZ)
    {
        _dugSurfaceGrid.Add((gridPhi, gridTheta));
        _dugVoxels.Add((voxelX, voxelY, voxelZ));
    }

    /// <summary>Returns true if the surface grid cell is a dungeon entry point (staircase to underground).</summary>
    public bool IsSurfaceEntry(long gridPhi, long gridTheta) => _surfaceEntryGrid.Contains((gridPhi, gridTheta));

    /// <summary>Marks a surface grid cell as a dungeon entry point.</summary>
    public void SetSurfaceEntry(long gridPhi, long gridTheta) => _surfaceEntryGrid.Add((gridPhi, gridTheta));

    /// <summary>Adds a surface entry position with spherical coordinates for cycling.</summary>
    public void AddSurfaceEntryPosition(double theta, double phi, long absX, long absY, long absZ, int dungeonIndex)
        => _surfaceEntries.Add((theta, phi, absX, absY, absZ, dungeonIndex));

    /// <summary>All registered surface dungeon entry positions.</summary>
    public IReadOnlyList<(double Theta, double Phi, long AbsX, long AbsY, long AbsZ, int DungeonIndex)> SurfaceEntryPositions => _surfaceEntries;
}
