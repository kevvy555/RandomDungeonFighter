using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;

namespace RandomDungeonFighter.CoreGameEngine.Items.Assembly;

/// <summary>
/// Builds part-id pools suitable for weapon generation from persisted part definitions.
/// </summary>
public static class WeaponPartCandidates
{
    public static WeaponPartPoolsResult FromDefinitionStore(IDefinitionStore defs)
    {
        var allParts = defs.GetAllParts();

        var structuralWeaponFrames = allParts
            .Where(p => p.Category == PartCategory.Structural)
            .Where(p => p.StructuralAssemblyRole == StructuralAssemblyRole.WeaponFrame)
            .Where(p => p.Anchors.Any(a => a.Kind == AnchorKind.Major))
            .Select(p => p.Id)
            .OrderBy(id => id.Value, StringComparer.Ordinal)
            .ToList();

        var finishingWeaponStriking = allParts
            .Where(p => p.Category == PartCategory.Finishing)
            .Where(p => p.FinishingAssemblyRole == FinishingAssemblyRole.WeaponStriking)
            .Select(p => p.Id)
            .OrderBy(id => id.Value, StringComparer.Ordinal)
            .ToList();

        return new WeaponPartPoolsResult(structuralWeaponFrames, finishingWeaponStriking);
    }
}

public sealed record WeaponPartPoolsResult(
    IReadOnlyList<DefinitionId> StructuralWeaponFrames,
    IReadOnlyList<DefinitionId> FinishingWeaponStriking);
