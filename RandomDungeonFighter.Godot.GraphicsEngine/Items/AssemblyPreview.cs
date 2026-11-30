using Godot;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting.Queries;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.Godot.GraphicsEngine.World;

namespace RandomDungeonFighter.Godot.GraphicsEngine.Items;

/// <summary>Read-only projection of the canonical assembly. World units are normalized
/// only for viewing, not written back to the item.</summary>
public sealed class AssemblyPreview
{
    public SubViewportContainer Root {get;}=new(){Stretch=true,CustomMinimumSize=new Vector2(420,300),SizeFlagsVertical=Control.SizeFlags.ExpandFill};
    private readonly Node3D _orbit=new(),_model=new();
    private readonly Camera3D _camera=new(){Position=new Vector3(0,0,3),Current=true,Fov=45};
    private readonly TerrainMaterialPalette _palette;
    private readonly Dictionary<EntityId,MeshInstance3D> _parts=new();
    public event Action<EntityId>? PartPicked;

    public AssemblyPreview(TerrainMaterialPalette palette)
    {
        _palette=palette;
        var viewport=new SubViewport{Size=new Vector2I(480,360),OwnWorld3D=true,RenderTargetUpdateMode=SubViewport.UpdateMode.Always};
        Root.AddChild(viewport);
        var world=new Node3D();viewport.AddChild(world);
        world.AddChild(_camera);world.AddChild(_orbit);_orbit.AddChild(_model);
        world.AddChild(new DirectionalLight3D{RotationDegrees=new Vector3(-35,-25,0),LightEnergy=1.4f});
        world.AddChild(new WorldEnvironment{Environment=new global::Godot.Environment
        {
            BackgroundMode=global::Godot.Environment.BGMode.Color,BackgroundColor=new Color(.08f,.10f,.14f),
            AmbientLightSource=global::Godot.Environment.AmbientSource.Color,AmbientLightColor=Colors.White,AmbientLightEnergy=.5f
        }});
        _orbit.Rotation=new Vector3(-.2f,.45f,0);Root.GuiInput+=Input;
    }

    public void Clear()
    {
        foreach(var node in _model.GetChildren()){_model.RemoveChild(node);node.QueueFree();}
        _parts.Clear();
    }

    public void Show(ItemInstance item,IDefinitionStore definitions,EntityId? selected,bool showAnchors,PhysicalSnapCandidate? snap)
    {
        Clear();
        if(item.Parts.Count==0)return;
        if(!item.Parts.ContainsKey(item.RootPartId))throw new InvalidOperationException("Assembly root is missing.");
        // Use true assembly-space offsets and dimensions; the held-item mesh's
        // world-size clamp is not appropriate for the authoring canvas.
        var origin=item.Parts[item.RootPartId].Transform;
        double extent=1;
        foreach(var p in item.Parts.Values)
        {
            var t=p.Transform;
            extent=Math.Max(extent,Math.Max(Math.Abs(t.X-origin.X),Math.Max(Math.Abs(t.Y-origin.Y),Math.Abs(t.Z-origin.Z)))+
                Math.Max(p.Width*t.ScaleX,Math.Max(p.Height*t.ScaleY,p.Depth*t.ScaleZ)));
        }
        var scale=(float)(1.2/extent);
        Vector3 Position(double x,double y,double z)=>new((float)(x-origin.X)*scale,-(float)(y-origin.Y)*scale,(float)(z-origin.Z)*scale);
        foreach(var p in item.Parts.Values)
        {
            var t=p.Transform;var q=t.Orientation();
            var mesh=new MeshInstance3D
            {
                Mesh=new BoxMesh{Size=new Vector3((float)(p.Width*t.ScaleX)*scale,(float)(p.Height*t.ScaleY)*scale,(float)(p.Depth*t.ScaleZ)*scale)},
                Position=Position(t.X,t.Y,t.Z),Quaternion=new Quaternion(-q.X,q.Y,-q.Z,q.W),
                MaterialOverride=new StandardMaterial3D{AlbedoColor=p.PartId==selected?Colors.Gold:_palette.GetColor(p.MaterialId)}
            };
            _model.AddChild(mesh);_parts.Add(p.PartId,mesh);
            if(!showAnchors||!definitions.TryGetPart(p.DefinitionId,out var def))continue;
            foreach(var a in def.Anchors)
            {
                var point=PhysicalAssemblySnap.AnchorPosition(t,a.Visual);
                var highlighted=snap is not null&&snap.Slot.PartId==p.PartId&&snap.Slot.AnchorSlotId==a.AnchorSlotId;
                _model.AddChild(new MeshInstance3D{Position=Position(point.X,point.Y,point.Z),
                    Mesh=new SphereMesh{Radius=.022f,Height=.044f},
                    MaterialOverride=new StandardMaterial3D{AlbedoColor=highlighted?Colors.LimeGreen:a.Kind==AnchorKind.Major?Colors.Orange:Colors.Cyan,
                        NoDepthTest=true,ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded}});
            }
        }
    }

    private void Input(InputEvent input)
    {
        if(input is InputEventMouseMotion motion&&(motion.ButtonMask&MouseButtonMask.Left)!=0)
        {
            _orbit.RotateY(motion.Relative.X*.01f);_orbit.RotateX(motion.Relative.Y*.01f);
            Root.AcceptEvent();
        }
        else if(input is InputEventMouseMotion pan&&(pan.ButtonMask&MouseButtonMask.Middle)!=0)
        {
            _camera.Position+=new Vector3(-pan.Relative.X,pan.Relative.Y,0)*.003f;Root.AcceptEvent();
        }
        else if(input is InputEventMouseButton{Pressed:true} button)
        {
            if(button.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
            {
                var pos=_camera.Position;pos.Z=Math.Clamp(pos.Z+(button.ButtonIndex==MouseButton.WheelUp?-.2f:.2f),.5f,8);
                _camera.Position=pos;Root.AcceptEvent();
            }
            else if(button.ButtonIndex==MouseButton.Right)
            {
                Pick(button.Position);Root.AcceptEvent();
            }
        }
    }

    private void Pick(Vector2 cursor)
    {
        var origin=_camera.ProjectRayOrigin(cursor);var direction=_camera.ProjectRayNormal(cursor);
        EntityId? selected=null;var best=float.PositiveInfinity;
        foreach(var (id,mesh) in _parts)
        {
            if(mesh.Mesh is not BoxMesh box)continue;
            var inv=mesh.GlobalTransform.AffineInverse();
            var local=inv*origin;var ray=inv*(origin+direction)-local;
            var half=box.Size/2;float near=0,far=float.PositiveInfinity;
            for(var axis=0;axis<3;axis++)
            {
                if(Math.Abs(ray[axis])<1e-7)
                {
                    if(Math.Abs(local[axis])>half[axis]){far=-1;break;}
                    continue;
                }
                var a=(-half[axis]-local[axis])/ray[axis];var b=(half[axis]-local[axis])/ray[axis];
                near=Math.Max(near,Math.Min(a,b));far=Math.Min(far,Math.Max(a,b));
                if(far<near)break;
            }
            if(far>=near&&near<best){selected=id;best=near;}
        }
        if(selected.HasValue)PartPicked?.Invoke(selected.Value);
    }
}
