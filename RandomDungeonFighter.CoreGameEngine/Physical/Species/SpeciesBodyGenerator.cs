using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Physical.Species;

/// <summary>
/// Procedurally generates a creature's body parts from a <see cref="SpeciesDefinition"/>.
/// Results are deterministic for a given seed.
/// </summary>
public sealed class SpeciesBodyGenerator
{
    private readonly ISpeciesDefinitionService? _speciesService;

    public SpeciesBodyGenerator() { }

    public SpeciesBodyGenerator(ISpeciesDefinitionService speciesService)
    {
        _speciesService = speciesService ?? throw new ArgumentNullException(nameof(speciesService));
    }

    /// <summary>
    /// Generates a flat list of <see cref="BodyPartComponent"/> instances for the given species ID.
    /// Resolves the definition via the injected <see cref="ISpeciesDefinitionService"/>.
    /// </summary>
    public List<BodyPartComponent> Generate(
        string speciesId,
        int seed,
        Func<DefinitionId, double>? densityResolver = null)
    {
        if (_speciesService == null)
            throw new InvalidOperationException(
                "Cannot resolve species by ID without an ISpeciesDefinitionService. Use the Generate(SpeciesDefinition, ...) overload or provide the service at construction.");

        var species = _speciesService.GetDefinition(speciesId)
            ?? throw new KeyNotFoundException($"Species '{speciesId}' not found in ISpeciesDefinitionService.");

        return Generate(species, seed, densityResolver);
    }

    /// <summary>
    /// Generates a flat list of <see cref="BodyPartComponent"/> instances for the given species.
    /// </summary>
    /// <param name="species">The species definition describing body-part slots and size ranges.</param>
    /// <param name="seed">Seed for deterministic generation. Same seed → same body.</param>
    /// <param name="densityResolver">
    /// Optional delegate to resolve material density from a <see cref="DefinitionId"/>.
    /// When provided, each part's mass is automatically computed from dimensions x density.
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

        // Generate organs as child body parts linked to their containing external part.
        GenerateOrgans(species, densityResolver, parts);

        return parts;
    }

    // ── Private helpers ──────────────────────────────────────────────────

    private static void GenerateSlots(
        IReadOnlyList<BodyPartSlotTemplate> slots,
        SpeciesDefinition species,
        double targetHeight,
        Random rng,
        Func<DefinitionId, double>? densityResolver,
        List<BodyPartComponent> output,
        double? parentScale = null,
        int? parentSideIndex = null)
    {
        // Compute the raw sum of mid-heights across all slots (using 1 count per slot) so
        // we can scale dimensions proportionally to the target body height.
        // When called for sub-parts, reuse the parent's scale factor to avoid inflating
        // tiny sub-part dimensions (e.g. eyes, ears) with a disproportionate scale.
        double scale;
        if (parentScale.HasValue)
        {
            scale = parentScale.Value;
        }
        else
        {
            double rawMidHeight = ComputeRawMidHeight(slots);
            scale = rawMidHeight > 0.0 ? targetHeight / rawMidHeight : 1.0;
        }

        foreach (var slot in slots)
        {
            int count = rng.Next(slot.MinCount, slot.MaxCount + 1);
            for (int i = 0; i < count; i++)
            {
                // Paired sub-parts (e.g. 2 ears under 1 head) must get their own
                // SideIndex (0 = left, 1 = right) so the layout can distinguish sides.
                // Only single-instance sub-parts inherit the parent's SideIndex.
                // Paired lateral sub-parts (e.g. two ears on one head) get distinct SideIndex values.
                // Longitudinal sets on one side (e.g. five fingers on one hand) inherit the parent's SideIndex.
                int sideIndex = (parentSideIndex.HasValue && count == 2) ? i : (parentSideIndex ?? i);
                var part = CreatePart(slot, species, scale, rng, densityResolver, sideIndex);
                output.Add(part);

                // Recurse into sub-parts using the same scale factor so their
                // dimensions remain proportional to their defined size ranges.
                // Sub-parts inherit the parent's SideIndex only when unpaired.
                if (slot.SubParts is { Count: > 0 })
                    GenerateSlots(slot.SubParts, species, targetHeight, rng, densityResolver, output, parentScale: scale, parentSideIndex: sideIndex);
            }
        }
    }

    private static BodyPartComponent CreatePart(
        BodyPartSlotTemplate slot,
        SpeciesDefinition species,
        double scale,
        Random rng,
        Func<DefinitionId, double>? densityResolver,
        int sideIndex)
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
            SideIndex = sideIndex,
            AimedStrikePenalty = species.AimedStrikePenalties != null
                && species.AimedStrikePenalties.TryGetValue(slot.PartType, out var penalty)
                ? penalty
                : 0f,
        };

        part.MaterialId = materialId;
        return part;
    }

    /// <summary>
    /// Generates organ body parts from the species' <see cref="SpeciesDefinition.Organs"/> list.
    /// Each organ becomes a <see cref="BodyPartComponent"/> linked to its containing external part
    /// via <see cref="BodyPartComponent.ParentBodyPartId"/> / <see cref="BodyPartComponent.ChildOrganIds"/>.
    /// </summary>
    private static void GenerateOrgans(
        SpeciesDefinition species,
        Func<DefinitionId, double>? densityResolver,
        List<BodyPartComponent> parts)
    {
        if (species.Organs == null || species.Organs.Count == 0)
            return;

        // Index external parts by PartType for fast lookup.
        var partsByType = parts
            .Where(p => p.ParentBodyPartId == null)
            .GroupBy(p => p.PartType)
            .ToDictionary(g => g.Key, g => g.ToList());

        foreach (var organDef in species.Organs)
        {
            if (!partsByType.TryGetValue(organDef.ContainedIn, out var containers))
                continue;

            // Distribute organs across all matching container parts.
            // For single-container types (Head, Torso) this is straightforward.
            // For paired containers (e.g. lungs in Torso) all organs go to the first match.
            var container = containers[0];

            for (int i = 0; i < organDef.Count; i++)
            {
                DefinitionId materialId = species.DefaultBodyMaterialId;

                var organ = new BodyPartComponent(
                    componentId: EntityId.New(),
                    definitionId: new DefinitionId(organDef.OrganType.ToString()),
                    partType: organDef.OrganType,
                    width: 0.05,
                    height: 0.05,
                    depth: 0.05,
                    densityResolver: densityResolver)
                {
                    ParentBodyPartId = container.ComponentId.Value,
                    OrganHealth = 1.0f,
                    OrganType = organDef.OrganType.ToString(),
                    BleedRateMultiplier = 0.0,
                    CanRegenerate = false,
                };

                organ.MaterialId = materialId;

                container.ChildOrganIds.Add(organ.ComponentId.Value);
                parts.Add(organ);
            }
        }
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
