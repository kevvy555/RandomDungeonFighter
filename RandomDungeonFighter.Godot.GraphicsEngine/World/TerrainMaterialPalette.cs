using Godot;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.Godot.GraphicsEngine.Creatures;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.Godot.GraphicsEngine.World;

public sealed class TerrainMaterialPalette(MaterialColorLookup? lookup,LegacyCreatureTextures? creatureTextures=null)
{
    public LegacyCreatureTextures? CreatureTextures {get;}=creatureTextures;
    private readonly Dictionary<AnatomicalPartShape.Profile,ArrayMesh> _profiles=new();
    private SphereMesh? _sphere;
    private BoxMesh? _box;
    public Mesh CreatureMesh(BodyPartType type,bool textured)
    {
        if(AnatomicalPartShape.For(type) is { } profile)
        {
            if(!_profiles.TryGetValue(profile,out var mesh))
                _profiles.Add(profile,mesh=AnatomicalProfileMesh.Build(profile));
            return mesh;
        }
        if(type==BodyPartType.Head&&textured&&CreatureTextures is { } headTextures)return headTextures.Head;
        if(PhysicalRigSnapshot.IsRounded(type))
            return _sphere??=new SphereMesh{Radius=.5f,Height=1,RadialSegments=24,Rings=12};
        if(textured&&CreatureTextures is { } textures)return textures.Box;
        return _box??=new BoxMesh{Size=Vector3.One};
    }
    public Color GetColor(DefinitionId? material)
    {
        var argb = lookup?.GetColor(material.GetValueOrDefault()) ?? 0xFF505050u;
        return new Color(((argb >> 16) & 255) / 255f, ((argb >> 8) & 255) / 255f,
            (argb & 255) / 255f, 1);
    }
}
