using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.ContentProviders;
using RandomDungeonFighter.CoreGameEngine.World.Navigation;
using RandomDungeonFighter.CoreGameEngine.World.Adapters;
namespace RandomDungeonFighter.CoreGameEngine.World.Generation;

/// <summary>Display-friendly info for a registered structure.</summary>
public sealed record StructureDisplayInfo(string Kind, IReadOnlyList<(string Label, string Value)> Properties);

/// <summary>
/// Additive structure state for a celestial body — tracks generated dungeon structures
/// (rooms, corridors, doors, junctions) and their associated metadata.
/// Coordinates are absolute tile positions.
/// </summary>
public sealed class VoxelStructureState
{
    private readonly HashSet<(long X, long Y, long Z)> _roomVoxels = [];
    private readonly HashSet<(long X, long Y, long Z)> _corridorVoxels = [];
    private readonly HashSet<(long X, long Y, long Z)> _doorVoxels = [];
    private readonly Dictionary<(long X, long Y, long Z), byte> _junctionVoxels = [];
    private readonly Dictionary<int, StructureDisplayInfo> _structureInfos = [];
    private readonly Dictionary<int, (long X, long Y, long Z)> _dungeonEntrances = [];
    private readonly Dictionary<(long X, long Y, long Z), DefinitionId> _voxelMaterialIds = [];
    private int _nextStructureId;

    /// <summary>Returns true if the voxel is a room tile.</summary>
    public bool IsRoom(long x, long y, long z) => _roomVoxels.Contains((x, y, z));

    /// <summary>Marks the voxel as a room tile (geometry dug state must be set separately via <see cref="VoxelGeometryState"/>).</summary>
    public void SetRoom(long x, long y, long z) => _roomVoxels.Add((x, y, z));

    /// <summary>Returns true if the voxel is a corridor tile.</summary>
    public bool IsCorridor(long x, long y, long z) => _corridorVoxels.Contains((x, y, z));

    /// <summary>Marks the voxel as a corridor tile (geometry dug state must be set separately via <see cref="VoxelGeometryState"/>).</summary>
    public void SetCorridor(long x, long y, long z) => _corridorVoxels.Add((x, y, z));

    /// <summary>Returns true if the voxel is a door tile.</summary>
    public bool IsDoor(long x, long y, long z) => _doorVoxels.Contains((x, y, z));

    /// <summary>Marks the voxel as a door tile (geometry dug state must be set separately via <see cref="VoxelGeometryState"/>).</summary>
    public void SetDoor(long x, long y, long z) => _doorVoxels.Add((x, y, z));

    /// <summary>Removes a door voxel from the structure set.</summary>
    public void UnsetDoor(long x, long y, long z) => _doorVoxels.Remove((x, y, z));

    /// <summary>Returns true if the voxel is a junction tile.</summary>
    public bool IsJunction(long x, long y, long z) => _junctionVoxels.ContainsKey((x, y, z));

    /// <summary>Returns the junction subtype byte (JunctionType ordinal), or 0 if not a junction.</summary>
    public byte GetJunctionSubtype(long x, long y, long z) => _junctionVoxels.TryGetValue((x, y, z), out var v) ? v : (byte)0;

    /// <summary>Marks the voxel as a junction tile with the given subtype (geometry dug state must be set separately via <see cref="VoxelGeometryState"/>).</summary>
    public void SetJunction(long x, long y, long z, byte subtype) => _junctionVoxels[(x, y, z)] = subtype;

    /// <summary>Registers display info for a placed structure.</summary>
    public void RegisterStructure(int structureId, StructureDisplayInfo info) => _structureInfos[structureId] = info;

    /// <summary>Returns the display info for a structure, or null if not registered.</summary>
    public StructureDisplayInfo? GetStructureInfo(int structureId) => _structureInfos.TryGetValue(structureId, out var v) ? v : null;

    /// <summary>Allocates and returns the next globally unique structure ID.</summary>
    public int NextStructureId() => _nextStructureId++;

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

    // ──────────────────────────────────────────────────────────────
    //  Per-voxel material IDs (sparse — only voxels differing from
    //  the body's default material need an entry)
    // ──────────────────────────────────────────────────────────────

    /// <summary>Returns the material ID for the voxel, or <c>default</c> if none is assigned.</summary>
    public DefinitionId GetMaterialId(long x, long y, long z)
        => _voxelMaterialIds.TryGetValue((x, y, z), out var id) ? id : default;

    /// <summary>Assigns a material ID to the voxel.</summary>
    public void SetMaterialId(long x, long y, long z, DefinitionId materialId)
        => _voxelMaterialIds[(x, y, z)] = materialId;

    /// <summary>Removes the explicit material assignment from the voxel (reverts to body default).</summary>
    public bool RemoveMaterialId(long x, long y, long z)
        => _voxelMaterialIds.Remove((x, y, z));

    /// <summary>Returns true if the voxel has an explicit material assignment.</summary>
    public bool HasMaterialId(long x, long y, long z)
        => _voxelMaterialIds.ContainsKey((x, y, z));

    // ── Serialization accessors ──

    /// <summary>All room voxel positions (read-only, for serialization).</summary>
    public IReadOnlyCollection<(long X, long Y, long Z)> RoomPositions => _roomVoxels;

    /// <summary>All corridor voxel positions (read-only, for serialization).</summary>
    public IReadOnlyCollection<(long X, long Y, long Z)> CorridorPositions => _corridorVoxels;

    /// <summary>All door voxel positions (read-only, for serialization).</summary>
    public IReadOnlyCollection<(long X, long Y, long Z)> DoorPositions => _doorVoxels;

    /// <summary>All junction entries (read-only, for serialization).</summary>
    public IReadOnlyDictionary<(long X, long Y, long Z), byte> JunctionEntries => _junctionVoxels;

    /// <summary>All structure display infos (read-only, for serialization).</summary>
    public IReadOnlyDictionary<int, StructureDisplayInfo> StructureInfoEntries => _structureInfos;

    /// <summary>All dungeon entrance positions (read-only, for serialization).</summary>
    public IReadOnlyDictionary<int, (long X, long Y, long Z)> DungeonEntranceEntries => _dungeonEntrances;

    /// <summary>All per-voxel material IDs (read-only, for serialization).</summary>
    public IReadOnlyDictionary<(long X, long Y, long Z), DefinitionId> VoxelMaterialEntries => _voxelMaterialIds;

    /// <summary>Current next structure ID counter (for serialization).</summary>
    public int CurrentNextStructureId => _nextStructureId;

    /// <summary>Restores the next structure ID counter (for deserialization).</summary>
    public void SetNextStructureId(int value) => _nextStructureId = value;
}
