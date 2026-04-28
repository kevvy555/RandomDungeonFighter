using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;

namespace RandomDungeonFighter.CoreGameEngine.Items.Generation;

/// <summary>
/// Generates storage container items (pouches, bags, sacks, backpacks).
/// These are single-part items and are not directly worn/held by slot.
/// </summary>
public sealed class ContainerGenerationProfile : IItemGenerationProfile
{
    private readonly IReadOnlyList<DefinitionId> _containerPartCandidates;
    private readonly IReadOnlyList<DefinitionId> _materialCandidates;

    /// <summary>Chance to generate one container per creature (0-1).</summary>
    public double GenerationChance { get; init; } = 0.35;

    public ContainerGenerationProfile(
        IReadOnlyList<DefinitionId> containerPartCandidates,
        IReadOnlyList<DefinitionId> materialCandidates)
    {
        _containerPartCandidates = containerPartCandidates ?? Array.Empty<DefinitionId>();
        _materialCandidates = materialCandidates ?? Array.Empty<DefinitionId>();
    }

    public IReadOnlyList<ItemGenerationRequest> CreateRequests(Random rng, IDefinitionStore defs)
    {
        if (_containerPartCandidates.Count == 0 ||
            _materialCandidates.Count == 0 ||
            rng.NextDouble() > GenerationChance)
        {
            return Array.Empty<ItemGenerationRequest>();
        }

        var partId = _containerPartCandidates[rng.Next(_containerPartCandidates.Count)];
        if (!defs.TryGetPart(partId, out var partDef) ||
            partDef.StructuralAssemblyRole != StructuralAssemblyRole.ContainerFrame)
        {
            return Array.Empty<ItemGenerationRequest>();
        }

        var validMaterials = _materialCandidates
            .Where(id => defs.TryGetMaterial(id, out _))
            .ToList();

        if (validMaterials.Count == 0)
            return Array.Empty<ItemGenerationRequest>();

        var materialId = validMaterials[rng.Next(validMaterials.Count)];

        return
        [
            new ItemGenerationRequest
            {
                AssemblyMode = ItemAssemblyMode.SinglePart,
                RootPartDefinitionId = partId,
                MaterialId = materialId,
                MQ = 50 + rng.Next(51),
                AQ = 50,
                IsWearable = false
            }
        ];
    }
}
