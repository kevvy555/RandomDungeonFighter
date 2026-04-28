using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;

namespace RandomDungeonFighter.CoreGameEngine.Items.Assembly;

/// <summary>
/// Builds the set of material ids suitable for random metal weapon generation from the
/// loaded <see cref="IDefinitionStore"/> (persisted / game definitions).
/// </summary>
public static class WeaponMaterialCandidates
{
    /// <summary>
    /// Returns material ids for all materials in the store with category <see cref="MaterialCategory.RefinedMetal"/>,
    /// ordered by id for stable behavior. Pass the result to <see cref="Generation.WeaponGenerationProfile"/>.
    /// </summary>
    public static IReadOnlyList<DefinitionId> FromDefinitionStore(IDefinitionStore defs)
    {
        return defs.GetAllMaterials()
            .Where(m => m.Category == MaterialCategory.RefinedMetal)
            .Where(m => m.StructuralSwatchSprites is { Count: > 0 })
            .Select(m => m.Id)
            .OrderBy(id => id.Value, System.StringComparer.Ordinal)
            .ToList();
    }
}
