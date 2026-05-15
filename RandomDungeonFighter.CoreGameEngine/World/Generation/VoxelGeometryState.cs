using System;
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
/// Subtractive geometry state for a celestial body â€” tracks which voxels have been
/// carved out of the default solid sphere. Coordinates are absolute tile positions.
/// </summary>
public sealed class VoxelGeometryState
{
    private readonly HashSet<(long X, long Y, long Z)> _dugVoxels = [];
    private readonly HashSet<(long GridPhi, long GridTheta)> _dugSurfaceGrid = [];
    private readonly HashSet<(long GridPhi, long GridTheta)> _surfaceEntryGrid = [];
    private readonly List<(double Theta, double Phi, long AbsX, long AbsY, long AbsZ, int DungeonIndex)> _surfaceEntries = [];
    private readonly HashSet<(long X, long Y, long Z)> _shaftVoxels = [];
    private readonly HashSet<(long X, long Y, long Z)> _stairsVoxels = [];
    private readonly Dictionary<(long X, long Y, long Z), VoxelErosionState> _erosionByVoxel = [];

    /// <summary>Number of voxels that have been dug out.</summary>
    public int DugCount => _dugVoxels.Count;

    /// <summary>Number of unique surface grid cells that have been dug.</summary>
    public int SurfaceGridCount => _dugSurfaceGrid.Count;

    /// <summary>All dug voxel positions (for underground Z-slice rendering).</summary>
    public IReadOnlyCollection<(long X, long Y, long Z)> DugPositions => _dugVoxels;

    /// <summary>Returns true if the voxel at the given absolute tile coordinates has been dug out.</summary>
    public bool IsDug(long x, long y, long z) => _dugVoxels.Contains((x, y, z));

    /// <summary>Marks the voxel at the given absolute tile coordinates as dug out.</summary>
    public void SetDug(long x, long y, long z)
    {
        _dugVoxels.Add((x, y, z));
        _erosionByVoxel.Remove((x, y, z));
    }

    /// <summary>Removes a voxel from the dug set, reverting it to solid rock. Does not affect stair or shaft sets.</summary>
    public void UndoDug(long x, long y, long z)
    {
        _dugVoxels.Remove((x, y, z));
        _erosionByVoxel.Remove((x, y, z));
    }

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

    /// <summary>Returns true if the surface grid cell has been dug.</summary>
    public bool IsSurfaceDug(long gridPhi, long gridTheta) => _dugSurfaceGrid.Contains((gridPhi, gridTheta));

    /// <summary>Marks a surface grid cell as dug. Also marks the corresponding 3D voxel.</summary>
    public void SetSurfaceDug(long gridPhi, long gridTheta, long voxelX, long voxelY, long voxelZ)
    {
        _dugSurfaceGrid.Add((gridPhi, gridTheta));
        _dugVoxels.Add((voxelX, voxelY, voxelZ));
        _erosionByVoxel.Remove((voxelX, voxelY, voxelZ));
    }

    /// <summary>Marks a surface grid cell as dug without adding a 3D voxel (for deserialization when voxels are already restored).</summary>
    public void SetSurfaceGridFlag(long gridPhi, long gridTheta) => _dugSurfaceGrid.Add((gridPhi, gridTheta));

    /// <summary>Returns true if the surface grid cell is a dungeon entry point (staircase to underground).</summary>
    public bool IsSurfaceEntry(long gridPhi, long gridTheta) => _surfaceEntryGrid.Contains((gridPhi, gridTheta));

    /// <summary>Marks a surface grid cell as a dungeon entry point.</summary>
    public void SetSurfaceEntry(long gridPhi, long gridTheta) => _surfaceEntryGrid.Add((gridPhi, gridTheta));

    /// <summary>Adds a surface entry position with spherical coordinates for cycling.</summary>
    public void AddSurfaceEntryPosition(double theta, double phi, long absX, long absY, long absZ, int dungeonIndex)
        => _surfaceEntries.Add((theta, phi, absX, absY, absZ, dungeonIndex));

    /// <summary>All registered surface dungeon entry positions.</summary>
    public IReadOnlyList<(double Theta, double Phi, long AbsX, long AbsY, long AbsZ, int DungeonIndex)> SurfaceEntryPositions => _surfaceEntries;

    /// <summary>
    /// Applies a packed one-bit-per-pixel erosion stamp to a voxel mask.
    /// </summary>
    public ErosionMaskMutationResult ApplyErosionMask(long x, long y, long z, int width, int height, byte[] stampBits)
    {
        if (IsDug(x, y, z))
            return new ErosionMaskMutationResult(false, 0);

        var requiredBytes = VoxelErosionState.PackedByteCount(width, height);
        if (stampBits.Length != requiredBytes)
            throw new InvalidOperationException($"Erosion stamp size mismatch: expected {requiredBytes} bytes, got {stampBits.Length}.");

        var key = (x, y, z);
        if (!_erosionByVoxel.TryGetValue(key, out var state))
        {
            state = new VoxelErosionState
            {
                Width = width,
                Height = height,
                MaskBits = new byte[requiredBytes]
            };
            _erosionByVoxel[key] = state;
        }

        if (state.Width != width || state.Height != height || state.MaskBits.Length != requiredBytes)
            throw new InvalidOperationException(
                $"Erosion mask dimensions changed for voxel ({x},{y},{z}): existing {state.Width}x{state.Height}, incoming {width}x{height}.");

        var changed = false;
        var removedAdded = 0;
        for (var i = 0; i < requiredBytes; i++)
        {
            var before = state.MaskBits[i];
            var after = (byte)(before | stampBits[i]);
            if (after == before)
                continue;

            changed = true;
            state.MaskBits[i] = after;
            removedAdded += CountSetBits((byte)(after & ~before));
        }

        if (!changed)
            return new ErosionMaskMutationResult(false, 0);

        state.RemovedPixelCount += removedAdded;
        state.Revision++;
        return new ErosionMaskMutationResult(true, removedAdded);
    }

    /// <summary>
    /// Applies a reverse packed mask (restoration) to a voxel erosion state.
    /// Bits set in <paramref name="restoreBits"/> are restored to solid.
    /// </summary>
    public ErosionMaskMutationResult RestoreErosionMask(long x, long y, long z, int width, int height, byte[] restoreBits)
    {
        if (IsDug(x, y, z))
            return new ErosionMaskMutationResult(false, 0);

        var requiredBytes = VoxelErosionState.PackedByteCount(width, height);
        if (restoreBits.Length != requiredBytes)
            throw new InvalidOperationException($"Erosion restore mask size mismatch: expected {requiredBytes} bytes, got {restoreBits.Length}.");

        var key = (x, y, z);
        if (!_erosionByVoxel.TryGetValue(key, out var state))
            return new ErosionMaskMutationResult(false, 0);

        if (state.Width != width || state.Height != height || state.MaskBits.Length != requiredBytes)
            throw new InvalidOperationException(
                $"Erosion mask dimensions changed for voxel ({x},{y},{z}): existing {state.Width}x{state.Height}, incoming {width}x{height}.");

        var changed = false;
        var restoredPixels = 0;
        for (var i = 0; i < requiredBytes; i++)
        {
            var before = state.MaskBits[i];
            var after = (byte)(before & ~restoreBits[i]);
            if (after == before)
                continue;

            changed = true;
            state.MaskBits[i] = after;
            restoredPixels += CountSetBits((byte)(before & ~after));
        }

        if (!changed)
            return new ErosionMaskMutationResult(false, 0);

        state.RemovedPixelCount = Math.Max(0, state.RemovedPixelCount - restoredPixels);
        if (state.RemovedPixelCount == 0)
            _erosionByVoxel.Remove(key);
        else
            state.Revision++;

        return new ErosionMaskMutationResult(true, restoredPixels);
    }

    /// <summary>
    /// Gets erosion state for a voxel, if present.
    /// </summary>
    public bool TryGetErosionState(long x, long y, long z, out VoxelErosionState state)
        => _erosionByVoxel.TryGetValue((x, y, z), out state!);

    /// <summary>
    /// Clears erosion metadata for a voxel.
    /// </summary>
    public void ClearErosionState(long x, long y, long z)
        => _erosionByVoxel.Remove((x, y, z));

    /// <summary>
    /// Restores erosion metadata for a voxel, used by savegame load.
    /// </summary>
    public void RestoreErosionState(long x, long y, long z, VoxelErosionState state)
    {
        if (state is null)
            throw new ArgumentNullException(nameof(state));

        _erosionByVoxel[(x, y, z)] = state;
    }

    /// <summary>
    /// Read-only erosion entries for serialization.
    /// </summary>
    public IEnumerable<(long X, long Y, long Z, VoxelErosionState State)> ErosionEntries
    {
        get
        {
            foreach (var kvp in _erosionByVoxel)
                yield return (kvp.Key.X, kvp.Key.Y, kvp.Key.Z, kvp.Value);
        }
    }

    // â”€â”€ Serialization accessors â”€â”€

    /// <summary>All shaft voxel positions (read-only, for serialization).</summary>
    public IReadOnlyCollection<(long X, long Y, long Z)> ShaftPositions => _shaftVoxels;

    /// <summary>All stairs voxel positions (read-only, for serialization).</summary>
    public IReadOnlyCollection<(long X, long Y, long Z)> StairsPositions => _stairsVoxels;

    /// <summary>All dug surface grid cells (read-only, for serialization).</summary>
    public IReadOnlyCollection<(long GridPhi, long GridTheta)> DugSurfaceGridCells => _dugSurfaceGrid;

    /// <summary>All surface entry grid cells (read-only, for serialization).</summary>
    public IReadOnlyCollection<(long GridPhi, long GridTheta)> SurfaceEntryGridCells => _surfaceEntryGrid;

    private static int CountSetBits(byte value)
    {
        var count = 0;
        var v = value;
        while (v != 0)
        {
            count += v & 1;
            v >>= 1;
        }
        return count;
    }
}
