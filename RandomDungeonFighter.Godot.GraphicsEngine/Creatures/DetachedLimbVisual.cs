using Godot;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.Godot.GraphicsEngine.World;

namespace RandomDungeonFighter.Godot.GraphicsEngine.Creatures;

/// <summary>One rigid visual assembly for one detached object. Both held and
/// ground representations consume the persisted root-relative primitives.</summary>
internal static class DetachedLimbVisual
{
    public static Node3D Build(DetachedAnatomyShape anatomy,TerrainMaterialPalette palette)
    {
        anatomy.Validate();
        var root=new Node3D();
        foreach(var part in anatomy.Parts)
        {
            var q=part.Rotation();
            root.AddChild(new MeshInstance3D
            {
                Mesh=palette.CreatureMesh(part.Type,false),
                MaterialOverride=new StandardMaterial3D{AlbedoColor=palette.GetColor(new DefinitionId(part.MaterialId))},
                Position=new Vector3(part.X,part.Y,part.Z),
                Quaternion=new Quaternion(q.X,q.Y,q.Z,q.W),
                Scale=new Vector3(part.Width,part.Height,part.Depth)
            });
        }
        return root;
    }
}
