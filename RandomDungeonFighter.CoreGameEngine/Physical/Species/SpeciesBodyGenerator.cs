using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Physical.Species;

/// <summary>
/// Procedurally generates a creature's body parts from a <see cref="SpeciesDefinition"/>.
/// Results are deterministic for a given seed.
/// </summary>
public sealed class SpeciesBodyGenerator
{
    /// <summary>
    /// Generates a flat list of <see cref="BodyPartComponent"/> instances for the given species.
    /// </summary>
    /// <param name="species">The species definition describing body-part slots and size ranges.</param>
    /// <param name="seed">Seed for deterministic generation. Same seed → same body.</param>
    /// <param name="densityResolver">
    /// Optional delegate to resolve material density from a <see cref="DefinitionId"/>.
    /// When provided, each part's mass is automatically computed from dimensions × density.
    /// </param>
    /// <returns>Flat ordered list of all generated body parts.</returns>
    public List<BodyPartComponent> Generate(
        SpeciesDefinition species,
        int seed,
        Func<DefinitionId, double>? densityResolver = null)
    {
        var rng = new Random(seed);
        var parts = new List<BodyPartComponent>();

        // Determine the actual total height for proportional scaling.
        double targetHeight = Lerp(species.MinTotalHeight, species.MaxTotalHeight, rng.NextDouble());

        GenerateSlots(species.BodyPartSlots, species, targetHeight, rng, densityResolver, parts);

        return parts;
    }

    // ── Private helpers ──────────────────────────────────────────────────

    private static void GenerateSlots(
        IReadOnlyList<BodyPartSlotTemplate> slots,
        SpeciesDefinition species,
        double targetHeight,
        Random rng,
        Func<DefinitionId, double>? densityResolver,
        List<BodyPartComponent> output)
    {
        // Compute the raw sum of mid-heights across all slots (using 1 count per slot) so
        // we can scale dimensions proportionally to the target body height.
        double rawMidHeight = ComputeRawMidHeight(slots);
        double scale = rawMidHeight > 0.0 ? targetHeight / rawMidHeight : 1.0;

        foreach (var slot in slots)
        {
            int count = rng.Next(slot.MinCount, slot.MaxCount + 1);
            for (int i = 0; i < count; i++)
            {
                var part = CreatePart(slot, species, scale, rng, densityResolver);
                output.Add(part);

                // Recurse into sub-parts (stub — keeps flat list for MVP)
                if (slot.SubParts is { Count: > 0 })
                    GenerateSlots(slot.SubParts, species, targetHeight, rng, densityResolver, output);
            }
        }
    }

    private static BodyPartComponent CreatePart(
        BodyPartSlotTemplate slot,
        SpeciesDefinition species,
        double scale,
        Random rng,
        Func<DefinitionId, double>? densityResolver)
    {
        // Dimensions scaled proportionally so the overall body fits the target height.
        double width  = Lerp(slot.MinWidth,  slot.MaxWidth,  rng.NextDouble()) * scale;
        double height = Lerp(slot.MinHeight, slot.MaxHeight, rng.NextDouble()) * scale;
        double depth  = Lerp(slot.MinDepth,  slot.MaxDepth,  rng.NextDouble()) * scale;

        DefinitionId materialId = slot.MaterialOverride ?? species.DefaultBodyMaterialId;

        var part = new BodyPartComponent(
            componentId:     EntityId.New(),
            definitionId:    new DefinitionId(slot.PartType.ToString()),
            partType:        slot.PartType,
            width:           width,
            height:          height,
            depth:           depth,
            densityResolver: densityResolver)
        {
            BleedRateMultiplier = slot.BleedRateMultiplier,
            Tissues = slot.Tissues,
            SpritePathTemplate = slot.SpritePathTemplate,
        };

        part.MaterialId = materialId;
        return part;
    }

    /// <summary>
    /// Sums the mid-point heights across one instance of each slot (used to compute a scale factor).
    /// </summary>
    private static double ComputeRawMidHeight(IReadOnlyList<BodyPartSlotTemplate> slots)
    {
        double total = 0.0;
        foreach (var slot in slots)
            total += (slot.MinHeight + slot.MaxHeight) / 2.0;
        return total;
    }

    private static double Lerp(double min, double max, double t) => min + (max - min) * t;
}
