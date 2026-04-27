using System.Collections.Generic;
using System.Linq;

namespace RandomDungeonFighter.CoreGameEngine.Physical.Components;

/// <summary>
/// Restores plausible <see cref="BodyPartComponent.SideIndex"/> values for documents
/// that never persisted them (all parts default to 0 when missing).
/// </summary>
public static class BodyPartSideIndexMigration
{
    /// <summary>
    /// If there are exactly two root external parts of a paired lateral type and both have
    /// <see cref="BodyPartComponent.SideIndex"/> 0, assign 0 and 1 in stable (component id) order.
    /// </summary>
    public static void ApplyLegacyPairedPartFix(IReadOnlyList<BodyPartComponent> parts)
    {
        var rootExternal = parts
            .Where(p => p.ParentBodyPartId is null && !p.IsOrgan)
            .ToList();

        BodyPartType[] paired =
        [
            BodyPartType.UpperLeg,
            BodyPartType.LowerLeg,
            BodyPartType.Foot,
            BodyPartType.UpperArm,
            BodyPartType.LowerArm,
            BodyPartType.Hand,
        ];

        foreach (var partType in paired)
        {
            var group = rootExternal
                .Where(p => p.PartType == partType)
                .OrderBy(p => p.ComponentId.Value)
                .ToList();

            if (group.Count == 2 && group[0].SideIndex == 0 && group[1].SideIndex == 0)
            {
                group[0].SideIndex = 0;
                group[1].SideIndex = 1;
            }
        }
    }
}
