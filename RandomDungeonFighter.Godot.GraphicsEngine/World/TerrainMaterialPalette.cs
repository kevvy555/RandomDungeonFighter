using Godot;
using RandomDungeonFighter.Godot.GraphicsEngine.Creatures;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.Godot.GraphicsEngine.World;

public sealed class TerrainMaterialPalette(MaterialColorLookup? lookup,LegacyCreatureTextures? creatureTextures=null)
{
    public LegacyCreatureTextures? CreatureTextures {get;}=creatureTextures;
    public Color GetColor(DefinitionId? material)
    {
        var argb = lookup?.GetColor(material.GetValueOrDefault()) ?? 0xFF505050u;
        return new Color(((argb >> 16) & 255) / 255f, ((argb >> 8) & 255) / 255f,
            (argb & 255) / 255f, 1);
    }
}
