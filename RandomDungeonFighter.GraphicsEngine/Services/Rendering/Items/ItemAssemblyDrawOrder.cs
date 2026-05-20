using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.GraphicsEngine.Rendering.Items;

namespace RandomDungeonFighter.GraphicsEngine.Rendering.Items;

/// <summary>
/// Draw order for baked assemblies: structural under finishing under augment.
/// </summary>
internal static class ItemAssemblyDrawOrder
{
    public static void SortByCategory(List<PartLayoutEntry> entries, IDefinitionStore definitionStore)
    {
        entries.Sort((a, b) =>
        {
            var orderA = GetOrder(a, definitionStore);
            var orderB = GetOrder(b, definitionStore);
            return orderA != orderB ? orderA.CompareTo(orderB) : 0;
        });
    }

    private static int GetOrder(PartLayoutEntry entry, IDefinitionStore definitionStore)
    {
        if (entry.Part is null || !definitionStore.TryGetPart(entry.Part.DefinitionId, out var def))
            return 99;

        return def.Category switch
        {
            PartCategory.Structural => 0,
            PartCategory.Finishing => 1,
            PartCategory.Augment => 2,
            _ => 3
        };
    }
}
