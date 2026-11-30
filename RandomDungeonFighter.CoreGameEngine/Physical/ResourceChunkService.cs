using System;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.Physical;

/// <summary>
/// Service for resource chunk operations: merge-on-pickup, mass splitting, and cubic reshaping.
/// </summary>
public static class ResourceChunkService
{
    /// <summary>
    /// Purity tolerance for merge-on-pickup. Chunks with purity within this range
    /// of each other are considered compatible and will be merged.
    /// </summary>
    public const double PurityMergeTolerance = 0.10;

    /// <summary>
    /// Returns true if two resource chunks can be merged (same material, purity within ±10%).
    /// </summary>
    public static bool CanMerge(ResourceChunkEntity a, ResourceChunkEntity b)
    {
        if (a.MaterialId != b.MaterialId || a.ProcessingState != b.ProcessingState || !a.IsActive || !b.IsActive)
            return false;

        return Math.Abs(a.Purity - b.Purity) <= PurityMergeTolerance;
    }

    /// <summary>
    /// Merges chunk <paramref name="source"/> into <paramref name="target"/>.
    /// The target's mass increases, purity becomes a mass-weighted average,
    /// and dimensions are recalculated as a cube from the combined volume.
    /// The source chunk should be discarded after this call.
    /// </summary>
    public static void Merge(ResourceChunkEntity target, ResourceChunkEntity source)
    {
        var targetVolume = target.Width * target.Height * target.Depth;
        var sourceVolume = source.Width * source.Height * source.Depth;
        var combinedVolume = targetVolume + sourceVolume;

        // Mass-weighted average purity
        var targetMass = target.Mass;
        var sourceMass = source.Mass;
        var totalMass = targetMass + sourceMass;

        if (totalMass > 0.0)
            target.Purity = (target.Purity * targetMass + source.Purity * sourceMass) / totalMass;

        // Mass-weighted average yield
        if (totalMass > 0.0)
            target.Yield = (target.Yield * targetMass + source.Yield * sourceMass) / totalMass;

        // Recalculate cubic dimensions from combined volume
        var side = (float)Math.Cbrt(combinedVolume);
        target.Width = side;
        target.Height = side;
        target.Depth = side;
    }

    /// <summary>
    /// Consumes a specified mass from a resource chunk, shrinking its dimensions proportionally.
    /// Returns the actual mass consumed (may be less if the chunk has insufficient mass).
    /// If the chunk is fully consumed, its dimensions are set to zero and IsActive set to false.
    /// </summary>
    public static double ConsumeMass(ResourceChunkEntity chunk, double requestedMass)
    {
        var currentMass = chunk.Mass;
        if (currentMass <= 0.0 || requestedMass <= 0.0)
            return 0.0;

        var consumed = Math.Min(requestedMass, currentMass);
        var remainingMass = currentMass - consumed;

        if (remainingMass < 0.001)
        {
            // Fully consumed
            chunk.Width = 0f;
            chunk.Height = 0f;
            chunk.Depth = 0f;
            chunk.IsActive = false;
        }
        else
        {
            // Shrink proportionally (maintain cubic shape)
            var ratio = remainingMass / currentMass;
            var volumeRatio = ratio; // mass ∝ volume (same density)
            var sideRatio = (float)Math.Cbrt(volumeRatio);
            chunk.Width *= sideRatio;
            chunk.Height *= sideRatio;
            chunk.Depth *= sideRatio;
        }

        return consumed;
    }

    /// <summary>
    /// Creates a cubic <see cref="ResourceChunkEntity"/> with the given mass and density.
    /// Dimensions are derived so that <c>density × volume == mass</c>.
    /// Used for material refunds and crafting byproducts.
    /// </summary>
    public static ResourceChunkEntity CreateFromMass(
        DefinitionId materialId,
        double mass,
        double density,
        double purity = 1.0,
        double yield = 1.0)
    {
        var volume = density > 0.0 ? mass / density : 1.0;
        var side = (float)Math.Cbrt(Math.Max(volume, 0.0));

        return new ResourceChunkEntity(
            materialId,
            width: side,
            height: side,
            depth: side,
            purity: purity,
            yield: yield,
            densityResolver: _ => density);
    }
}
