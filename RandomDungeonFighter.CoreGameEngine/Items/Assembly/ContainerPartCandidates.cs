using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;

namespace RandomDungeonFighter.CoreGameEngine.Items.Assembly;

/// <summary>
/// Builds the set of structural container frame part ids from definitions.
/// </summary>
public static class ContainerPartCandidates
{
    public static IReadOnlyList<DefinitionId> FromDefinitionStore(IDefinitionStore defs)
    {
        return defs.GetAllParts()
            .Where(p => p.Category == PartCategory.Structural)
            .Where(p => p.StructuralAssemblyRole == StructuralAssemblyRole.ContainerFrame)
            .Select(p => p.Id)
            .OrderBy(id => id.Value, StringComparer.Ordinal)
            .ToList();
    }
}
