using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Regions;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay.Session;

/// <summary>
/// Voxel HP and erosion mask operations for <see cref="GameSessionController"/>.
/// </summary>
public static class GameSessionVoxelPolicy
{
    /// <summary>
    /// Returns the remaining HP fraction (0.0-1.0) for the voxel at the given absolute coordinates.
    /// Returns 1.0 if the voxel has never been hit or is not tracked.
    /// </summary>
    public static double GetVoxelHpFraction(CelestialBodyState? digState, long absX, long absY, long absZ)
        => digState?.GetVoxelHpFraction(absX, absY, absZ) ?? 1.0;

    /// <summary>
    /// Applies a packed erosion stamp mask to the voxel erosion state.
    /// </summary>
    public static ErosionMaskMutationResult ApplyVoxelErosionMask(
        CelestialBodyState? digState,
        long absX,
        long absY,
        long absZ,
        int width,
        int height,
        byte[] stampBits)
    {
        if (stampBits.Length == 0)
            return new ErosionMaskMutationResult(false, 0);

        if (digState is null || digState.IsDug(absX, absY, absZ))
            return new ErosionMaskMutationResult(false, 0);

        return digState.ApplyErosionMask(absX, absY, absZ, width, height, stampBits);
    }

    /// <summary>
    /// Applies a reverse packed erosion mask (restoration) to a voxel.
    /// </summary>
    public static ErosionMaskMutationResult RestoreVoxelErosionMask(
        CelestialBodyState? digState,
        long absX,
        long absY,
        long absZ,
        int width,
        int height,
        byte[] restoreBits)
    {
        if (restoreBits.Length == 0)
            return new ErosionMaskMutationResult(false, 0);

        if (digState is null || digState.IsDug(absX, absY, absZ))
            return new ErosionMaskMutationResult(false, 0);

        return digState.RestoreErosionMask(absX, absY, absZ, width, height, restoreBits);
    }

    /// <summary>
    /// Gets persisted erosion state for a voxel if available.
    /// </summary>
    public static bool TryGetVoxelErosionState(
        CelestialBodyState? digState,
        long absX,
        long absY,
        long absZ,
        out VoxelErosionState state)
    {
        state = null!;
        if (digState is null)
            return false;

        return digState.TryGetErosionState(absX, absY, absZ, out state);
    }
}
