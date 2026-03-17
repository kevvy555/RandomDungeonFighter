using System;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Records;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Services;

namespace RandomDungeonFighter.CoreGameEngine.Services;

/// <summary>
/// Converts a successful <see cref="MineVoxelResult"/> into a raw
/// <see cref="MaterialInstance"/> that can be added to a player's inventory
/// or fed into the processing pipeline.
/// </summary>
public sealed class MiningYieldService
{
    private readonly IDefinitionStore _defs;

    /// <summary>Quantity of material yielded per mined voxel.</summary>
    private const double YieldPerVoxel = 1.0;

    /// <summary>Minimum raw purity for mined ore (0.0–1.0 scale).</summary>
    private const double MinRawPurity = 0.3;
    /// <summary>Maximum raw purity for mined ore (0.0–1.0 scale).</summary>
    private const double MaxRawPurity = 1.0;

    /// <summary>Default minimum yield factor for mined ore (0.0–1.0 scale).</summary>
    private const double MinYield = 0.01;
    /// <summary>Default maximum yield factor for mined ore (0.0–1.0 scale).</summary>
    private const double MaxYield = 1.0;

    public MiningYieldService(IDefinitionStore defs)
    {
        _defs = defs;
    }

    /// <summary>
    /// Creates a raw <see cref="MaterialInstance"/> from a successful mining result.
    /// Each ore deposit gets a deterministic random purity and yield based on its
    /// spatial position, so every voxel in the same deposit shares the same values
    /// but different deposits vary.
    /// Returns <c>null</c> if the result was unsuccessful or the material ID is unknown.
    /// </summary>
    public MaterialInstance? CreateYield(MineVoxelResult result)
    {
        if (!result.Success)
            return null;

        if (result.MaterialId == default)
            return null;

        if (!_defs.TryGetMaterial(result.MaterialId, out var def))
            return null;

        // Derive deterministic purity and yield from position.
        // We quantise coordinates so nearby voxels in the same deposit share values
        // (one "deposit region" ≈ 8×8×8 voxels).
        var regionX = result.AbsX >> 3;
        var regionY = result.AbsY >> 3;
        var regionZ = result.AbsZ >> 3;

        // Use per-material ranges if defined, otherwise fall back to service-wide defaults.
        var purityRange = def.MiningPurityRange ?? new MiningStatRange(MinRawPurity, MaxRawPurity);
        var yieldRange  = def.MiningYieldRange  ?? new MiningStatRange(MinYield, MaxYield);

        var purity = DeriveNormalisedHash(regionX, regionY, regionZ, seed: 7919);
        purity = purityRange.Min + purity * (purityRange.Max - purityRange.Min);
        purity = Math.Round(purity, 2);

        var yieldNorm = DeriveNormalisedHash(regionX, regionY, regionZ, seed: 6271);
        var yieldVal  = yieldRange.Min + yieldNorm * (yieldRange.Max - yieldRange.Min);
        var yieldInt  = (int)Math.Round(yieldVal * 100.0);

        return MaterialInstanceAdapter.CreateRawInstance(
            result.MaterialId,
            YieldPerVoxel,
            _defs,
            purity: purity,
            yield: yieldInt / 100.0);
    }

    /// <summary>
    /// Deterministic hash → [0, 1) for the given region coordinates and seed.
    /// </summary>
    private static double DeriveNormalisedHash(long rx, long ry, long rz, int seed)
    {
        unchecked
        {
            var h = (ulong)seed * 2654435761UL;
            h ^= (ulong)(rx * 1640531527L);
            h ^= (ulong)(ry * 2246822519L);
            h ^= (ulong)(rz * 3266489917L);
            h = (h ^ (h >> 30)) * 0xbf58476d1ce4e5b9UL;
            h = (h ^ (h >> 27)) * 0x94d049bb133111ebUL;
            h ^= h >> 31;
            return (h & 0x00FFFFFFU) / (double)0x01000000U;
        }
    }
}
