using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;

namespace RandomDungeonFighter.CoreGameEngine.Items.Generation;

/// <summary>
/// Produces zero or one weapon generation request by picking random structural
/// and finishing parts from injected candidate pools.
/// When the structural part has two or more Major anchors, there is a
/// <see cref="DualHeadChance"/> probability of a dual-headed weapon.
/// </summary>
public sealed class WeaponGenerationProfile : IItemGenerationProfile
{
    private const double DualHeadChance = 0.25;
    private const int DefaultAq = 50;

    private readonly IReadOnlyList<DefinitionId> _structuralCandidates;
    private readonly IReadOnlyList<DefinitionId> _finishingCandidates;
    private readonly IReadOnlyList<DefinitionId> _materialCandidates;

    public WeaponGenerationProfile(
        IReadOnlyList<DefinitionId> structuralCandidates,
        IReadOnlyList<DefinitionId> finishingCandidates,
        IReadOnlyList<DefinitionId> materialCandidates)
    {
        _structuralCandidates = structuralCandidates ?? Array.Empty<DefinitionId>();
        _finishingCandidates = finishingCandidates ?? Array.Empty<DefinitionId>();
        _materialCandidates = materialCandidates ?? Array.Empty<DefinitionId>();
    }

    public IReadOnlyList<ItemGenerationRequest> CreateRequests(Random rng, IDefinitionStore defs)
    {
        if (_materialCandidates.Count == 0 ||
            _structuralCandidates.Count == 0 ||
            _finishingCandidates.Count == 0)
        {
            return Array.Empty<ItemGenerationRequest>();
        }

        var materialId = PickValidMaterial(rng, defs);
        if (materialId is null)
            return Array.Empty<ItemGenerationRequest>();

        var structDefId = _structuralCandidates[rng.Next(_structuralCandidates.Count)];
        if (!defs.TryGetPart(structDefId, out var structDef))
            return Array.Empty<ItemGenerationRequest>();

        var majorAnchors = new List<string>();
        foreach (var anchor in structDef.Anchors)
        {
            if (anchor.Kind == AnchorKind.Major)
                majorAnchors.Add(anchor.AnchorSlotId);
        }

        if (majorAnchors.Count == 0)
            return Array.Empty<ItemGenerationRequest>();

        var finishDefId1 = _finishingCandidates[rng.Next(_finishingCandidates.Count)];
        if (!defs.TryGetPart(finishDefId1, out _))
            return Array.Empty<ItemGenerationRequest>();

        var dualHead = majorAnchors.Count >= 2 && rng.NextDouble() < DualHeadChance;
        DefinitionId? finishDefId2 = null;

        if (dualHead)
        {
            finishDefId2 = _finishingCandidates[rng.Next(_finishingCandidates.Count)];
            if (!defs.TryGetPart(finishDefId2.Value, out _))
            {
                dualHead = false;
                finishDefId2 = null;
            }
        }

        var mq = 50 + rng.Next(51);

        var request = new ItemGenerationRequest
        {
            AssemblyMode = dualHead ? ItemAssemblyMode.WeaponDualHead : ItemAssemblyMode.WeaponSingleHead,
            RootPartDefinitionId = structDefId,
            MaterialId = materialId.Value,
            MQ = mq,
            AQ = DefaultAq,
            FinishingPartId1 = finishDefId1,
            FinishingPartId2 = finishDefId2,
        };

        return [request];
    }

    private DefinitionId? PickValidMaterial(Random rng, IDefinitionStore defs)
    {
        var valid = new List<DefinitionId>();
        foreach (var id in _materialCandidates)
        {
            if (defs.TryGetMaterial(id, out _))
                valid.Add(id);
        }

        return valid.Count == 0 ? null : valid[rng.Next(valid.Count)];
    }
}
