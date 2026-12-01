using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Animation;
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

        var dimensions = new Dictionary<BodyPartSlotTemplate, Dictionary<int, Dimensions>>(ReferenceEqualityComparer.Instance);
        GenerateSlots(species.BodyPartSlots, species, rng, densityResolver, parts, dimensions);
        ScaleStandingHeight(parts, targetHeight);

        // Generate organs as child body parts linked to their containing external part.
        GenerateOrgans(species, densityResolver, parts);

        return parts;
    }

    // ── Private helpers ──────────────────────────────────────────────────

    private readonly record struct Dimensions(double Width, double Height, double Depth);

    private static void GenerateSlots(
        IReadOnlyList<BodyPartSlotTemplate> slots,
        SpeciesDefinition species,
        Random rng,
        Func<DefinitionId, double>? densityResolver,
        List<BodyPartComponent> output,
        Dictionary<BodyPartSlotTemplate, Dictionary<int, Dimensions>> shared,
        int? parentSideIndex = null)
    {
        foreach (var slot in slots)
        {
            int count = rng.Next(slot.MinCount, slot.MaxCount + 1);
            for (int i = 0; i < count; i++)
            {
                int sideIndex = parentSideIndex.HasValue && count > 1 ? i : parentSideIndex ?? i;
                var sample = new Dimensions(
                    Lerp(slot.MinWidth, slot.MaxWidth, rng.NextDouble()),
                    Lerp(slot.MinHeight, slot.MaxHeight, rng.NextDouble()),
                    Lerp(slot.MinDepth, slot.MaxDepth, rng.NextDouble()));
                // Keep the random stream independent of whether symmetry is enabled.
                // Adjacent indices are bilateral pairs; separate slots or opt-out
                // templates can describe deliberately asymmetric anatomy.
                if (slot.SharePairedDimensions && (count > 1 || parentSideIndex.HasValue))
                {
                    if (!shared.TryGetValue(slot, out var pairs))
                        shared.Add(slot, pairs = new Dictionary<int, Dimensions>());
                    var pairIndex = i / 2;
                    if (pairs.TryGetValue(pairIndex, out var paired)) sample = paired;
                    else pairs.Add(pairIndex, sample);
                }
                var part = CreatePart(slot, species, sample, densityResolver, sideIndex);
                output.Add(part);
                if (slot.SubParts is { Count: > 0 })
                    GenerateSlots(slot.SubParts, species, rng, densityResolver, output, shared, sideIndex);
            }
        }
    }

    private static void ScaleStandingHeight(List<BodyPartComponent> parts, double targetHeight)
    {
        if (parts.Count == 0) return;
        var layout = CreatureRigLayout.Build(parts);
        foreach(var part in layout.Parts)part.Part.Attachment=part.StableAttachment;
        var height = layout.BoundsSize.Y;
        if (!double.IsFinite(targetHeight) || targetHeight <= 0 || height <= 0)
            throw new InvalidOperationException("Species has invalid standing height.");
        var scale = targetHeight / height;
        foreach (var part in parts)
        {
            part.Width *= scale;
            part.Height *= scale;
            part.Depth *= scale;
        }
    }

    private static BodyPartComponent CreatePart(
        BodyPartSlotTemplate slot,
        SpeciesDefinition species,
        Dimensions dimensions,
        Func<DefinitionId, double>? densityResolver,
        int sideIndex)
    {
        DefinitionId materialId = slot.MaterialOverride ?? species.DefaultBodyMaterialId;

        var part = new BodyPartComponent(
            componentId:     EntityId.New(),
            definitionId:    new DefinitionId(slot.PartType.ToString()),
            partType:        slot.PartType,
            width:           dimensions.Width,
            height:          dimensions.Height,
            depth:           dimensions.Depth,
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

    private static double Lerp(double min, double max, double t) => min + (max - min) * t;
}
