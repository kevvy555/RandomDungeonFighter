using Godot;
using RandomDungeonFighter.Application.DungeonGen;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.Godot.GraphicsEngine.World;

/// <summary>Native 3D overview of actual generated excavation, with optional Z
/// filtering. One instanced mesh per kind, not a node per voxel.</summary>
public sealed class DungeonGenerationPreview
{
    private readonly Node3D _orbit=new(),_geometry=new();
    private readonly Camera3D _camera=new(){Position=new Vector3(0,0,3.8f),Current=true,Fov=45};
    private IReadOnlyList<PreviewRun> _runs=[];
    private DungeonPreviewData.PlanetPreview? _planet;
    private int _size;
    public SubViewportContainer Root {get;}=new(){Stretch=true,CustomMinimumSize=new Vector2(420,330),SizeFlagsVertical=Control.SizeFlags.ExpandFill};

    public DungeonGenerationPreview()
    {
        var view=new SubViewport{Size=new Vector2I(640,480),OwnWorld3D=true,RenderTargetUpdateMode=SubViewport.UpdateMode.WhenVisible};
        Root.AddChild(view);
        var world=new Node3D();view.AddChild(world);world.AddChild(_camera);world.AddChild(_orbit);_orbit.AddChild(_geometry);
        world.AddChild(new WorldEnvironment{Environment=new global::Godot.Environment{
            BackgroundMode=global::Godot.Environment.BGMode.Color,BackgroundColor=new Color(.07f,.09f,.13f),
            AmbientLightSource=global::Godot.Environment.AmbientSource.Color,AmbientLightColor=Colors.White,AmbientLightEnergy=.7f}});
        world.AddChild(new DirectionalLight3D{RotationDegrees=new Vector3(-40,-30,0),LightEnergy=1.1f});
        Root.GuiInput+=Input;Reset();
    }
    public void Reset()
    {
        _orbit.Rotation=new Vector3(-.45f,.45f,0);_camera.Position=new Vector3(0,0,3.8f);
    }

    public void Show(DungeonPreviewData.PlanetPreview planet,int size,IReadOnlyList<PreviewRun> runs,long? layer)
    {
        _planet=planet;_size=size;_runs=runs;ShowLayer(layer);
    }

    public void ShowLayer(long? layer)
    {
        ClearMeshes();
        if(_planet is not { } p)return;
        var shape=p.Shape;
        var scale=1f/(float)(shape.Radius*_size);
        foreach(var group in _runs.Where(r=>!layer.HasValue||r.Z==layer.Value).GroupBy(r=>r.Kind))
        {
            var rows=group.ToArray();
            var mesh=new BoxMesh{Size=Vector3.One,Material=new StandardMaterial3D{AlbedoColor=ColorFor(group.Key)}};
            var instances=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,Mesh=mesh,InstanceCount=rows.Length};
            for(var i=0;i<rows.Length;i++)
            {
                var r=rows[i];
                var center=new Vector3((float)(r.X+r.Length*.5-shape.CenterX*_size)*scale,
                    (float)(r.Z+.5-shape.CenterZ*_size)*scale,-(float)(r.Y+.5-shape.CenterY*_size)*scale);
                var basis=Basis.Identity.Scaled(new Vector3(r.Length*scale,scale,scale));
                instances.SetInstanceTransform(i,new Transform3D(basis,center));
            }
            _geometry.AddChild(new MultiMeshInstance3D{Multimesh=instances});
        }
        // Wireframe globe gives scale/context without hiding the excavated volume.
        var globe=new SphereMesh{Radius=1,Height=2,RadialSegments=32,Rings=16};
        var material=new StandardMaterial3D{AlbedoColor=new Color(.5f,.6f,.7f,.055f),
            Transparency=BaseMaterial3D.TransparencyEnum.Alpha,CullMode=BaseMaterial3D.CullModeEnum.Disabled};
        _geometry.AddChild(new MeshInstance3D{Mesh=globe,MaterialOverride=material});
    }
    public void Clear(){_planet=null;_runs=[];ClearMeshes();}
    private void ClearMeshes()
    {
        foreach(var child in _geometry.GetChildren()){_geometry.RemoveChild(child);child.QueueFree();}
    }
    private static Color ColorFor(PreviewCellKind kind)=>kind switch
    {
        PreviewCellKind.Room=>Colors.SkyBlue,PreviewCellKind.Corridor=>Colors.LightGray,
        PreviewCellKind.Door=>Colors.Orange,PreviewCellKind.Stairs=>Colors.Gold,
        PreviewCellKind.Shaft=>Colors.Magenta,PreviewCellKind.Junction=>Colors.LimeGreen,
        _=>Colors.Gray
    };
    private void Input(InputEvent input)
    {
        if(input is InputEventMouseMotion motion&&(motion.ButtonMask&MouseButtonMask.Left)!=0)
        {_orbit.RotateY(motion.Relative.X*.01f);_orbit.RotateX(motion.Relative.Y*.01f);Root.AcceptEvent();}
        else if(input is InputEventMouseMotion pan&&(pan.ButtonMask&MouseButtonMask.Middle)!=0)
        {_camera.Position+=new Vector3(-pan.Relative.X,pan.Relative.Y,0)*.004f;Root.AcceptEvent();}
        else if(input is InputEventMouseButton{Pressed:true} b&&b.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
        {var pos=_camera.Position;pos.Z=Math.Clamp(pos.Z+(b.ButtonIndex==MouseButton.WheelUp?-.15f:.15f),.35f,10);_camera.Position=pos;Root.AcceptEvent();}
    }
}
