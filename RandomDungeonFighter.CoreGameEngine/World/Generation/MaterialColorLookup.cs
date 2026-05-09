using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;

using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.ContentProviders;
using RandomDungeonFighter.CoreGameEngine.World.Navigation;
using RandomDungeonFighter.CoreGameEngine.World.Adapters;
namespace RandomDungeonFighter.CoreGameEngine.World.Generation;

/// <summary>
/// Builds a fast lookup from <see cref="DefinitionId"/> to packed ARGB map colour.
/// Used by renderers to colour rock/wall tiles based on material composition.
/// The packed value matches <see cref="MaterialDef.MapColor"/> (0xAARRGGBB).
/// </summary>
public sealed class MaterialColorLookup
{
    private readonly Dictionary<DefinitionId, uint> _colors = [];

    /// <summary>Fallback colour returned when a material has no <see cref="MaterialDef.MapColor"/>.</summary>
    public uint DefaultColor { get; }

    public MaterialColorLookup(IDefinitionStore defs, uint defaultColor = 0xFF505050)
    {
        DefaultColor = defaultColor;

        foreach (var mat in defs.GetAllMaterials())
        {
            if (mat.MapColor != 0)
                _colors[mat.Id] = mat.MapColor;
        }
    }

    /// <summary>
    /// Returns the packed ARGB map colour for a material, or <see cref="DefaultColor"/>
    /// if the material is unknown or has no colour assigned.
    /// </summary>
    public uint GetColor(DefinitionId materialId)
    {
        if (materialId == default)
            return DefaultColor;

        return _colors.TryGetValue(materialId, out var color) ? color : DefaultColor;
    }
}
