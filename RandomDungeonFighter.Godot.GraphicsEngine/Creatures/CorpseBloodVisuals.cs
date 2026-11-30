using RandomDungeonFighter.CoreGameEngine.Input;
using Godot;
using RandomDungeonFighter.CoreGameEngine.Physical;

namespace RandomDungeonFighter.Godot.GraphicsEngine.Creatures;

/// <summary>Bounded primitive counterpart to the legacy corpse splatter renderer.
/// Count, colour and existence are read from the authoritative death state.</summary>
internal sealed class CorpseBloodVisuals(Node3D parent)
{
    private readonly List<MeshInstance3D> _blobs=new();
    private readonly SphereMesh _mesh=new(){Radius=.5f,Height=1,RadialSegments=8,Rings=4};
    private int _count;
    private uint _color;
    private Guid _id;
    private float _extent;
    private bool _debug;
    public void SetDebug(bool debug)
    {
        if(_debug==debug)return;
        _debug=debug;
        foreach(var blob in _blobs)
            if(blob.MaterialOverride is StandardMaterial3D material)
                material.ShadingMode=debug?BaseMaterial3D.ShadingModeEnum.Unshaded:BaseMaterial3D.ShadingModeEnum.PerPixel;
    }

    internal static Color BloodColor(uint rgba)=>new(
        ((rgba>>24)&255)/255f,((rgba>>16)&255)/255f,((rgba>>8)&255)/255f);

    public void Refresh(CreatureEntity creature,float extent)
    {
        var death=creature.DeathState;
        var count=creature.IsDead&&creature.IsActive&&death is not null
            ?Math.Clamp(death.HitCount,0,8)*4:0;
        count=Math.Min(count,30);
        var color=death?.BloodColorPacked??creature.Blood.BloodColorPacked;
        if(count==_count&&color==_color&&creature.Id.Value==_id&&extent==_extent)return;
        foreach(var blob in _blobs){parent.RemoveChild(blob);blob.QueueFree();}
        _blobs.Clear();
        _count=count;_color=color;_id=creature.Id.Value;_extent=extent;
        if(count==0||!float.IsFinite(extent)||extent<=0)return;
        // Stable identity avoids re-randomizing on origin shifts, streaming or reload.
        var bytes=_id.ToByteArray();
        var random=new Random(BitConverter.ToInt32(bytes,0));
        var tint=BloodColor(color);
        for(var i=0;i<count;i++)
        {
            var width=extent*(.045f+(float)random.NextDouble()*.095f);
            var depth=width*(.6f+(float)random.NextDouble()*.8f);
            var blob=new MeshInstance3D
            {
                Mesh=_mesh,
                Position=new Vector3(((float)random.NextDouble()-.5f)*extent*1.2f,
                    -extent/2+extent*.012f,((float)random.NextDouble()-.5f)*extent*1.2f),
                Scale=new Vector3(width,extent*.008f,depth),
                MaterialOverride=new StandardMaterial3D{AlbedoColor=tint.Darkened((float)random.NextDouble()*.55f),
                    ShadingMode=_debug?BaseMaterial3D.ShadingModeEnum.Unshaded:BaseMaterial3D.ShadingModeEnum.PerPixel}
            };
            parent.AddChild(blob);_blobs.Add(blob);
        }
    }
}
