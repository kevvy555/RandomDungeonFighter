using System.Collections.Generic;

using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.ContentProviders;
using RandomDungeonFighter.CoreGameEngine.World.Navigation;
using RandomDungeonFighter.CoreGameEngine.World.Adapters;
namespace RandomDungeonFighter.CoreGameEngine.World.Generation;

/// <summary>
/// Per-voxel annotation metadata for a celestial body — directions, markers,
/// and structure ID assignments. These annotate existing voxels rather than
/// defining geometry or structure identity.
/// Coordinates are absolute tile positions.
/// </summary>
public sealed class VoxelMetadataState
{
    private readonly Dictionary<(long X, long Y, long Z), byte> _voxelDirections = [];
    private readonly Dictionary<(long X, long Y, long Z), byte> _voxelMarkers = [];
    private readonly Dictionary<(long X, long Y, long Z), int> _voxelStructureIds = [];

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

    /// <summary>Removes the structure ID for the voxel.</summary>
    public void RemoveStructureId(long x, long y, long z) => _voxelStructureIds.Remove((x, y, z));

    // ── Serialization accessors ──

    /// <summary>All direction entries (read-only, for serialization).</summary>
    public IReadOnlyDictionary<(long X, long Y, long Z), byte> DirectionEntries => _voxelDirections;

    /// <summary>All marker entries (read-only, for serialization).</summary>
    public IReadOnlyDictionary<(long X, long Y, long Z), byte> MarkerEntries => _voxelMarkers;

    /// <summary>All structure ID entries (read-only, for serialization).</summary>
    public IReadOnlyDictionary<(long X, long Y, long Z), int> StructureIdEntries => _voxelStructureIds;
}