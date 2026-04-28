using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;

namespace RandomDungeonFighter.CoreGameEngine.Items.Assembly;

/// <summary>
/// Builds the set of organic material ids suitable for generated container items
/// (pouches, bags, sacks, backpacks).
/// </summary>
public static class ContainerMaterialCandidates
{
    public static IReadOnlyList<DefinitionId> FromDefinitionStore(IDefinitionStore defs)
    {
        var preferred = defs.GetAllMaterials()
            .Where(m => m.Id.Value is "mat_cloth" or "mat_leather")
            .Select(m => m.Id)
            .OrderBy(id => id.Value, StringComparer.Ordinal)
            .ToList();

        if (preferred.Count > 0)
            return preferred;

        return defs.GetAllMaterials()
            .Where(m => m.Category == MaterialCategory.Organic)
            .Select(m => m.Id)
            .OrderBy(id => id.Value, StringComparer.Ordinal)
            .ToList();
    }
}
