using Godot;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;

namespace RandomDungeonFighter.Godot.GraphicsEngine.Items;

/// <summary>Native 3D preview of a real authoring definition. Display scale is
/// normalized for framing only; dimensions and anchor positions are not changed.</summary>
public sealed class PartDefinitionPreview
{
    public SubViewportContainer Root { get; } = new()
    {
        Stretch=true,CustomMinimumSize=new Vector2(420,300),
        SizeFlagsVertical=Control.SizeFlags.ExpandFill
    };
    private readonly Node3D _model=new();
    private readonly MeshInstance3D _part=new(){Mesh=new BoxMesh{Size=Vector3.One}};
    private readonly Node3D _anchors=new();
    private readonly Camera3D _camera=new(){Position=new Vector3(0,0,3),Current=true,Fov=45};
    public event Action<int>? AnchorPicked;
    public event Action<double,double,double>? SurfacePicked;
    private Vector3 _size;
    public PartDefinitionPreview()
    {
        var viewport=new SubViewport
        {
            Size=new Vector2I(480,360),OwnWorld3D=true,
            RenderTargetUpdateMode=SubViewport.UpdateMode.Always
        };
        Root.AddChild(viewport);
        var world=new Node3D();
        viewport.AddChild(world);
        world.AddChild(_camera);
        world.AddChild(new DirectionalLight3D {RotationDegrees=new Vector3(-30,-35,0),LightEnergy=1.2f});
        world.AddChild(new WorldEnvironment{Environment=new global::Godot.Environment
        {
            BackgroundMode=global::Godot.Environment.BGMode.Color,BackgroundColor=new Color(.08f,.1f,.14f),
            AmbientLightSource=global::Godot.Environment.AmbientSource.Color,
            AmbientLightColor=Colors.White,AmbientLightEnergy=.45f
        }});
        world.AddChild(_model);
        _model.AddChild(_part);
        _model.AddChild(_anchors);
        _part.MaterialOverride=new StandardMaterial3D{AlbedoColor=new Color(.65f,.7f,.77f)};
        SetPart(null);
        ResetView();
        Root.GuiInput+=OnInput;
    }

    public void SetPart(PartAuthoringDefinition? part)
    {
        foreach(var child in _anchors.GetChildren()){_anchors.RemoveChild(child);child.QueueFree();}
        _model.Visible=false;
        if(part is null||!Valid(part.DefaultWidth)||!Valid(part.DefaultHeight)||!Valid(part.DefaultDepth))return;
        var max=Math.Max(part.DefaultWidth,Math.Max(part.DefaultHeight,part.DefaultDepth));
        var size=new Vector3((float)(part.DefaultWidth/max),(float)(part.DefaultHeight/max),(float)(part.DefaultDepth/max));
        _part.Scale=size;
        _size=size;
        foreach(var anchor in part.Anchors)
        {
            if(!double.IsFinite(anchor.NormalizedX)||!double.IsFinite(anchor.NormalizedY)||!double.IsFinite(anchor.NormalizedZ))continue;
            var marker=new MeshInstance3D
            {
                Mesh=new SphereMesh{Radius=.035f,Height=.07f},
                Position=new Vector3((float)(anchor.NormalizedX-.5)*size.X,
                    -(float)(anchor.NormalizedY-.5)*size.Y,(float)(anchor.NormalizedZ-.5)*size.Z),
                MaterialOverride=new StandardMaterial3D
                {
                    AlbedoColor=anchor.Kind==AnchorKind.Major?Colors.Orange:Colors.Cyan,
                    ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
                    NoDepthTest=true
                }
            };
            _anchors.AddChild(marker);
        }
        _model.Visible=true;
    }

    public void ResetView()
    {
        _model.Rotation=new Vector3(-.2f,.45f,0);
        _camera.Position=new Vector3(0,0,3);
    }

    private void OnInput(InputEvent input)
    {
        if(input is InputEventMouseMotion motion&&(motion.ButtonMask&MouseButtonMask.Left)!=0)
        {
            _model.RotateY(motion.Relative.X*.01f);
            _model.RotateX(motion.Relative.Y*.01f);
            Root.AcceptEvent();
        }
        else if(input is InputEventMouseMotion pan&&(pan.ButtonMask&MouseButtonMask.Middle)!=0)
        {
            _camera.Position+=new Vector3(-pan.Relative.X,pan.Relative.Y,0)*.003f;
            Root.AcceptEvent();
        }
        else if(input is InputEventMouseButton {Pressed:true,ButtonIndex:MouseButton.Right} pick&&
            (AnchorPicked is not null||SurfacePicked is not null))
        {
            Pick(pick.Position);
            Root.AcceptEvent();
        }
        else if(input is InputEventMouseButton {Pressed:true} button&&
            button.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
        {
            var distance=Math.Clamp(_camera.Position.Z+(button.ButtonIndex==MouseButton.WheelUp?-.2f:.2f),1.4f,6f);
            _camera.Position=new Vector3(_camera.Position.X,_camera.Position.Y,distance);
            Root.AcceptEvent();
        }
    }

    private void Pick(Vector2 cursor)
    {
        if(!_model.Visible||!_model.IsInsideTree())return;
        var index=0;
        var nearest=-1;
        var best=14f;
        foreach(var node in _anchors.GetChildren())
        {
            if(node is Node3D marker&&!_camera.IsPositionBehind(marker.GlobalPosition))
            {
                var distance=_camera.UnprojectPosition(marker.GlobalPosition).DistanceTo(cursor);
                if(distance<best){best=distance;nearest=index;}
            }
            index++;
        }
        if(nearest>=0){AnchorPicked?.Invoke(nearest);return;}
        var inverse=_model.GlobalTransform.AffineInverse();
        var worldOrigin=_camera.ProjectRayOrigin(cursor);
        var origin=inverse*worldOrigin;
        var direction=inverse*(worldOrigin+_camera.ProjectRayNormal(cursor))-origin;
        var min=-_size/2;var max=_size/2;
        float near=0,far=float.PositiveInfinity;
        for(var axis=0;axis<3;axis++)
        {
            if(Math.Abs(direction[axis])<1e-7f)
            {
                if(origin[axis]<min[axis]||origin[axis]>max[axis])return;
                continue;
            }
            var a=(min[axis]-origin[axis])/direction[axis];
            var b=(max[axis]-origin[axis])/direction[axis];
            near=Math.Max(near,Math.Min(a,b));
            far=Math.Min(far,Math.Max(a,b));
            if(far<near)return;
        }
        var hit=origin+direction*near;
        SurfacePicked?.Invoke(Math.Clamp(hit.X/_size.X+.5,0,1),
            Math.Clamp(.5-hit.Y/_size.Y,0,1),Math.Clamp(hit.Z/_size.Z+.5,0,1));
    }

    private static bool Valid(double value)=>double.IsFinite(value)&&value>0;
}
