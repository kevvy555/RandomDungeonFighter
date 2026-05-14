using System;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

namespace RandomDungeonFighter.CoreGameEngine.Services.Mining;

/// <summary>
/// Converts a successful <see cref="MineVoxelResult"/> into a
/// <see cref="ResourceChunkEntity"/> with physical dimensions and mass.
/// </summary>
public sealed class MiningYieldService
{
    private readonly IDefinitionStore _defs;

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
    /// Creates a physical <see cref="ResourceChunkEntity"/> from a successful mining result.
    /// Chunk dimensions are cubic, derived from the base chunk volume.
    /// Each ore deposit gets deterministic random purity and yield based on spatial position.
    /// Returns <c>null</c> if the result was unsuccessful or no volume was emitted this hit.
    /// </summary>
    public ResourceChunkEntity? CreateChunkYield(MineVoxelResult result)
    {
        if (!result.Success)
            return null;

        if (result.MaterialId == default)
            throw new InvalidOperationException("Cannot create mining chunk: missing material id.");

        if (!_defs.TryGetMaterial(result.MaterialId, out var def))
            throw new InvalidOperationException($"Cannot create mining chunk: unknown material '{result.MaterialId.Value}'.");

        if (result.RemovedVolume <= 0.0)
            return null;

        // Derive deterministic purity and yield from position.
        var regionX = result.AbsX >> 3;
        var regionY = result.AbsY >> 3;
        var regionZ = result.AbsZ >> 3;

        var purityRange = def.MiningPurityRange ?? new MiningStatRange(MinRawPurity, MaxRawPurity);
        var yieldRange  = def.MiningYieldRange  ?? new MiningStatRange(MinYield, MaxYield);

        var purity = DeriveNormalisedHash(regionX, regionY, regionZ, seed: 7919);
        purity = purityRange.Min + purity * (purityRange.Max - purityRange.Min);
        purity = Math.Round(purity, 2);

        var yieldNorm = DeriveNormalisedHash(regionX, regionY, regionZ, seed: 6271);
        var yieldVal  = yieldRange.Min + yieldNorm * (yieldRange.Max - yieldRange.Min);
        var yieldFinal = Math.Round(yieldVal, 4);

        // Cubic chunk: side = cbrt(volume), using the exact emitted removed volume.
        var side = Math.Cbrt(result.RemovedVolume);

        // Resolve density so mass is computed correctly
        Func<DefinitionId, double>? densityResolver = null;
        if (def.BaseProps.Density > 0)
        {
            var density = def.BaseProps.Density;
            densityResolver = _ => density;
        }

        var chunk = new ResourceChunkEntity(
            result.MaterialId, side, side, side,
            purity, yieldFinal, densityResolver)
        {
            Name = def.DisplayName ?? result.MaterialId.Value,
            X = result.AbsX,
            Y = result.AbsY,
            Z = result.AbsZ,
            ChunkSurfaceHardness = def.BaseProps.StructuralStrength
        };

        return chunk;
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
