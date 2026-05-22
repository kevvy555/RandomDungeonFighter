using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Doors;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;

using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.ContentProviders;
using RandomDungeonFighter.CoreGameEngine.World.Navigation;
using RandomDungeonFighter.CoreGameEngine.World.Adapters;
namespace RandomDungeonFighter.CoreGameEngine.World.Regions;

/// <summary>
/// Coordinator that owns all persistent voxel state for a single celestial body.
/// Replaces <c>VoxelDigState</c> with a clean separation into three sub-states:
/// <see cref="Geometry"/> (subtractive carving), <see cref="Structures"/> (generated/placed content),
/// and <see cref="Metadata"/> (per-voxel annotations).
///
/// Exposes the same public API as the original <c>VoxelDigState</c> via delegating
/// methods so that callers can migrate incrementally.
///
/// Coordinates are absolute tile positions:
///   absX = segX * segmentSize + tileX,
///   absY = segY * segmentSize + tileY,
///   absZ = round(zSliceZ * segmentSize).
/// </summary>
public sealed class CelestialBodyState
{
    /// <summary>Subtractive geometry â€” which voxels have been carved/opened.</summary>
    public VoxelGeometryState Geometry { get; } = new();

    /// <summary>Additive structures â€” rooms, corridors, doors, junctions, placed content.</summary>
    public VoxelStructureState Structures { get; } = new();

    /// <summary>Per-voxel annotations â€” directions, markers, structure IDs.</summary>
    public VoxelMetadataState Metadata { get; } = new();

    /// <summary>Interactive door state manager — owns all door instances and their runtime state.</summary>
    public DoorManager Doors { get; } = new();

    /// <summary>
    /// Material composition profile for this celestial body. Controls what rock,
    /// ore, and soft ground materials appear at different depths. Null until assigned
    /// (e.g. during dungeon generation).
    /// </summary>
    public BodyMaterialProfile? MaterialProfile { get; set; }

    /// <summary>
    /// The dungeon layout metadata for this celestial body, set during dungeon generation.
    /// Used by the monster spawner to place monsters in rooms.
    /// </summary>
    public SphereDungeonLayout? DungeonLayout { get; set; }

    /// <summary>
    /// Transient monster list used as a bridge between <see cref="Creatures.Monsters.MonsterService"/>
    /// and the save/load flow. Populated before save, consumed on load.
    /// </summary>
    public List<MonsterInstance> Monsters { get; } = [];

    /// <summary>
    /// Transient dead monsters list used as a bridge for save/load.
    /// </summary>
    public List<MonsterInstance> DeadMonsters { get; } = [];

    /// <summary>
    /// Transient dropped items list used as a bridge for save/load.
    /// </summary>
    public List<DroppedItemEntity> DroppedItems { get; } = [];

    /// <summary>
    /// Resource chunks dropped on the ground (mined but not yet picked up).
    /// Populated before save, consumed on load.
    /// </summary>
    public List<ResourceChunkEntity> ResourceChunks { get; } = [];

    /// <summary>
    /// Placed objects on the ground (severed limbs, destroyed container spill, dropped items).
    /// Populated at runtime by <see cref="CoreGameEngine.Combat.SeveranceService"/> and
    /// <see cref="CoreGameEngine.Items.Containers.ContainerDestructionService"/>.
    /// Persisted across save/load.
    /// </summary>
    public List<PlacedObject> PlacedObjects { get; } = [];

    /// <summary>
    /// Key items generated during dungeon creation for locked doors.
    /// Transferred to the player's inventory when the session starts.
    /// </summary>
    public List<ItemInstance> GeneratedKeys { get; } = [];

    /// <summary>Partial HP for voxels that have been hit but not fully mined.</summary>
    public Dictionary<(long X, long Y, long Z), (double Current, double Max)> PartialVoxelHp { get; } = new();

    /// <summary>Removed volume queued for chunk emission per partially mined voxel.</summary>
    public Dictionary<(long X, long Y, long Z), double> PendingRemovedVolume { get; } = new();

    public double GetVoxelHpFraction(long absX, long absY, long absZ)
    {
        var key = (absX, absY, absZ);
        if (!PartialVoxelHp.TryGetValue(key, out var entry) || entry.Max <= 0)
            return 1.0;
        return Math.Clamp(entry.Current / entry.Max, 0.0, 1.0);
    }

    public bool TryGetVoxelHp(long absX, long absY, long absZ, out (double Current, double Max) entry)
        => PartialVoxelHp.TryGetValue((absX, absY, absZ), out entry);

    public void SetVoxelHp(long absX, long absY, long absZ, double current, double max)
        => PartialVoxelHp[(absX, absY, absZ)] = (current, max);

    public void RemoveVoxelHp(long absX, long absY, long absZ)
    {
        PartialVoxelHp.Remove((absX, absY, absZ));
        PendingRemovedVolume.Remove((absX, absY, absZ));
    }

    public bool TryGetPendingRemovedVolume(long absX, long absY, long absZ, out double pending)
        => PendingRemovedVolume.TryGetValue((absX, absY, absZ), out pending);

    public void SetPendingRemovedVolume(long absX, long absY, long absZ, double pending)
    {
        if (pending > 1e-12)
            PendingRemovedVolume[(absX, absY, absZ)] = pending;
        else
            PendingRemovedVolume.Remove((absX, absY, absZ));
    }

    public void ClearPendingRemovedVolume(long absX, long absY, long absZ)
        => PendingRemovedVolume.Remove((absX, absY, absZ));

    // â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    //  Geometry delegates
    // â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    /// <summary>Number of voxels that have been dug out.</summary>
    public int DugCount => Geometry.DugCount;

    /// <summary>Number of unique surface grid cells that have been dug.</summary>
    public int SurfaceGridCount => Geometry.SurfaceGridCount;

    /// <summary>All dug voxel positions (for underground Z-slice rendering).</summary>
    public IReadOnlyCollection<(long X, long Y, long Z)> DugPositions => Geometry.DugPositions;

    /// <summary>Returns true if the voxel at the given absolute tile coordinates has been dug out.</summary>
    public bool IsDug(long x, long y, long z) => Geometry.IsDug(x, y, z);

    /// <summary>Marks the voxel at the given absolute tile coordinates as dug out.</summary>
    public void SetDug(long x, long y, long z) => Geometry.SetDug(x, y, z);

    /// <summary>Removes a voxel from the dug set, reverting it to solid rock. Does not affect stair or shaft sets.</summary>
    public void UndoDug(long x, long y, long z) => Geometry.UndoDug(x, y, z);

    /// <summary>Returns true if the voxel is a vertical shaft tile (player can go up/down).</summary>
    public bool IsShaft(long x, long y, long z) => Geometry.IsShaft(x, y, z);

    /// <summary>Marks the voxel as a vertical shaft tile and also marks it as dug.</summary>
    public void SetShaft(long x, long y, long z) => Geometry.SetShaft(x, y, z);

    /// <summary>Returns true if the voxel is a stair tile connecting two dungeon levels.</summary>
    public bool IsStairs(long x, long y, long z) => Geometry.IsStairs(x, y, z);

    /// <summary>Marks the voxel as a stair tile connecting two dungeon levels, and also marks it as dug.</summary>
    public void SetStairs(long x, long y, long z) => Geometry.SetStairs(x, y, z);

    /// <summary>
    /// Finds the first stairs voxel at the given absolute Z level.
    /// Returns the (X, Y) absolute tile coordinates, or null if no stairs exist at that Z.
    /// </summary>
    public (long X, long Y)? FindFirstStairsAtZ(long absZ) => Geometry.FindFirstStairsAtZ(absZ);

    // â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    //  Structure delegates (cross-state: also marks dug in geometry)
    // â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    /// <summary>Returns true if the voxel is a room tile.</summary>
    public bool IsRoom(long x, long y, long z) => Structures.IsRoom(x, y, z);

    /// <summary>Marks the voxel as a room tile and also marks it as dug.</summary>
    public void SetRoom(long x, long y, long z)
    {
        Geometry.SetDug(x, y, z);
        Structures.SetRoom(x, y, z);
    }

    /// <summary>Returns true if the voxel is a corridor tile.</summary>
    public bool IsCorridor(long x, long y, long z) => Structures.IsCorridor(x, y, z);

    /// <summary>Marks the voxel as a corridor tile and also marks it as dug.</summary>
    public void SetCorridor(long x, long y, long z)
    {
        Geometry.SetDug(x, y, z);
        Structures.SetCorridor(x, y, z);
    }

    /// <summary>Returns true if the voxel is a door tile.</summary>
    public bool IsDoor(long x, long y, long z) => Structures.IsDoor(x, y, z);

    /// <summary>Marks the voxel as a door tile and also marks it as dug.</summary>
    public void SetDoor(long x, long y, long z)
    {
        Geometry.SetDug(x, y, z);
        Structures.SetDoor(x, y, z);
    }

    /// <summary>Removes a door voxel, reverting it to undug rock. Also clears structure ID metadata.</summary>
    public void UnsetDoor(long x, long y, long z)
    {
        Structures.UnsetDoor(x, y, z);
        Geometry.UndoDug(x, y, z);
        Metadata.RemoveStructureId(x, y, z);
    }

    /// <summary>Returns true if the voxel is a junction tile.</summary>
    public bool IsJunction(long x, long y, long z) => Structures.IsJunction(x, y, z);

    /// <summary>Returns the junction subtype byte (JunctionType ordinal), or 0 if not a junction.</summary>
    public byte GetJunctionSubtype(long x, long y, long z) => Structures.GetJunctionSubtype(x, y, z);

    /// <summary>Marks the voxel as a junction tile with the given subtype and also marks it as dug.</summary>
    public void SetJunction(long x, long y, long z, byte subtype)
    {
        Geometry.SetDug(x, y, z);
        Structures.SetJunction(x, y, z, subtype);
    }

    /// <summary>Registers display info for a placed structure.</summary>
    public void RegisterStructure(int structureId, StructureDisplayInfo info)
        => Structures.RegisterStructure(structureId, info);

    /// <summary>Returns the display info for a structure, or null if not registered.</summary>
    public StructureDisplayInfo? GetStructureInfo(int structureId)
        => Structures.GetStructureInfo(structureId);

    /// <summary>Allocates and returns the next globally unique structure ID.</summary>
    public int NextStructureId() => Structures.NextStructureId();

    /// <summary>
    /// Finds the DungeonEntranceStairs junction tile (subtype 6) nearest to the given
    /// absolute (X, Y) surface position. Returns null if no such junction exists.
    /// </summary>
    public (long X, long Y, long Z)? FindEntranceJunctionNear(long absX, long absY)
        => Structures.FindEntranceJunctionNear(absX, absY);

    /// <summary>Stores the confirmed underground entrance junction position for a dungeon.</summary>
    public void SetDungeonEntrance(int dungeonIndex, long x, long y, long z)
        => Structures.SetDungeonEntrance(dungeonIndex, x, y, z);

    /// <summary>Returns the underground entrance position for a dungeon, or null if not stored.</summary>
    public (long X, long Y, long Z)? GetDungeonEntrance(int dungeonIndex)
        => Structures.GetDungeonEntrance(dungeonIndex);

    // â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    //  Per-voxel material ID delegates
    // â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    /// <summary>Returns the material ID for the voxel, or <c>default</c> if none is assigned (use body default).</summary>
    public DefinitionId GetMaterialId(long x, long y, long z)
        => Structures.GetMaterialId(x, y, z);

    /// <summary>Assigns a material ID to the voxel.</summary>
    public void SetMaterialId(long x, long y, long z, DefinitionId materialId)
        => Structures.SetMaterialId(x, y, z, materialId);

    /// <summary>Removes the explicit material assignment from the voxel (reverts to body default).</summary>
    public bool RemoveMaterialId(long x, long y, long z)
        => Structures.RemoveMaterialId(x, y, z);

    /// <summary>Returns true if the voxel has an explicit material assignment.</summary>
    public bool HasMaterialId(long x, long y, long z)
        => Structures.HasMaterialId(x, y, z);

    // â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    //  Metadata delegates
    // â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    /// <summary>Returns the stored direction (CardinalDirection ordinal) for the voxel, or 255 if none.</summary>
    public byte GetDirection(long x, long y, long z) => Metadata.GetDirection(x, y, z);

    /// <summary>Sets the direction (CardinalDirection ordinal) for the voxel.</summary>
    public void SetDirection(long x, long y, long z, byte direction) => Metadata.SetDirection(x, y, z, direction);

    /// <summary>Returns the stored marker for the voxel: 0=none, 1=center, 2=input, 3=output.</summary>
    public byte GetMarker(long x, long y, long z) => Metadata.GetMarker(x, y, z);

    /// <summary>Sets the marker for the voxel: 1=center, 2=input, 3=output.</summary>
    public void SetMarker(long x, long y, long z, byte marker) => Metadata.SetMarker(x, y, z, marker);

    /// <summary>Returns the structure ID for the voxel, or -1 if none.</summary>
    public int GetStructureId(long x, long y, long z) => Metadata.GetStructureId(x, y, z);

    /// <summary>Sets the structure ID for the voxel.</summary>
    public void SetStructureId(long x, long y, long z, int structureId) => Metadata.SetStructureId(x, y, z, structureId);

    // â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    //  Surface delegates
    // â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    /// <summary>Returns true if the surface grid cell has been dug.</summary>
    public bool IsSurfaceDug(long gridPhi, long gridTheta) => Geometry.IsSurfaceDug(gridPhi, gridTheta);

    /// <summary>Marks a surface grid cell as dug. Also marks the corresponding 3D voxel.</summary>
    public void SetSurfaceDug(long gridPhi, long gridTheta, long voxelX, long voxelY, long voxelZ)
        => Geometry.SetSurfaceDug(gridPhi, gridTheta, voxelX, voxelY, voxelZ);

    /// <summary>Returns true if the surface grid cell is a dungeon entry point (staircase to underground).</summary>
    public bool IsSurfaceEntry(long gridPhi, long gridTheta) => Geometry.IsSurfaceEntry(gridPhi, gridTheta);

    /// <summary>Marks a surface grid cell as a dungeon entry point.</summary>
    public void SetSurfaceEntry(long gridPhi, long gridTheta) => Geometry.SetSurfaceEntry(gridPhi, gridTheta);

    /// <summary>Adds a surface entry position with spherical coordinates for cycling.</summary>
    public void AddSurfaceEntryPosition(double theta, double phi, long absX, long absY, long absZ, int dungeonIndex)
        => Geometry.AddSurfaceEntryPosition(theta, phi, absX, absY, absZ, dungeonIndex);

    /// <summary>All registered surface dungeon entry positions.</summary>
    public IReadOnlyList<(double Theta, double Phi, long AbsX, long AbsY, long AbsZ, int DungeonIndex)> SurfaceEntryPositions
        => Geometry.SurfaceEntryPositions;

    /// <summary>Applies an exact packed erosion stamp mask for a voxel.</summary>
    public ErosionMaskMutationResult ApplyErosionMask(long x, long y, long z, int width, int height, byte[] stampBits)
        => Geometry.ApplyErosionMask(x, y, z, width, height, stampBits);

    /// <summary>Applies reverse packed erosion mask restoration for a voxel.</summary>
    public ErosionMaskMutationResult RestoreErosionMask(long x, long y, long z, int width, int height, byte[] restoreBits)
        => Geometry.RestoreErosionMask(x, y, z, width, height, restoreBits);

    /// <summary>Returns true when erosion metadata exists for a voxel.</summary>
    public bool TryGetErosionState(long x, long y, long z, out VoxelErosionState state)
        => Geometry.TryGetErosionState(x, y, z, out state);

    /// <summary>Clears erosion metadata for the given voxel.</summary>
    public void ClearErosionState(long x, long y, long z)
        => Geometry.ClearErosionState(x, y, z);
}
