using System;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;

namespace RandomDungeonFighter.CoreGameEngine.Physical.Body;

/// <summary>
/// Builds the <see cref="Func{DefinitionId, Double}"/> used by <see cref="Components.BodyPartComponent"/>
/// so <see cref="Physical.PhysicalBase.Mass"/> is non-zero after persistence reload (DTOs do not store the delegate).
/// </summary>
public static class BodyPartDensityResolverFactory
{
    /// <summary>
    /// Fallback density (kg per cubic metre) when the store is missing or the material id is unknown.
    /// Matches <see cref="Creatures.Monsters.MonsterSpawner"/> / <see cref="Gameplay.CharacterSelectionController"/> behaviour.
    /// </summary>
    public const double FallbackDensityKgPerM3 = 1000.0;

    /// <summary>
    /// Resolves density from <paramref name="definitions"/>; falls back to <see cref="FallbackDensityKgPerM3"/> when unavailable.
    /// </summary>
    public static Func<DefinitionId, double> Create(IDefinitionStore? definitions)
    {
        return matId =>
        {
            if (definitions?.TryGetMaterial(matId, out var mat) == true)
                return mat.BaseProps.Density;
            return FallbackDensityKgPerM3;
        };
    }
}
