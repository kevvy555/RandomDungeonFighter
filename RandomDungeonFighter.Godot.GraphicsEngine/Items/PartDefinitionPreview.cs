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
        world.AddChild(new WorldEnvironment{Environment=new Godot.Environment
        {
            BackgroundMode=Godot.Environment.BGMode.Color,BackgroundColor=new Color(.08f,.1f,.14f),
            AmbientLightSource=Godot.Environment.AmbientSource.Color,
            AmbientLightColor=Colors.White,AmbientLightEnergy=.45f
        }});
        world.AddChild(_model);
        _model.AddChild(_part);
        _model.AddChild(_anchors);
        _part.MaterialOverride=new StandardMaterial3D{AlbedoColor=new Color(.65f,.7f,.77f)};
        SetPart(null);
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
        foreach(var anchor in part.Anchors)
        {
            if(!double.IsFinite(anchor.NormalizedX)||!double.IsFinite(anchor.NormalizedY))continue;
            // The existing anchor contract is planar XY; show it on that plane
            // rather than inventing an authoring depth coordinate.
            var marker=new MeshInstance3D
            {
                Mesh=new SphereMesh{Radius=.035f,Height=.07f},
                Position=new Vector3((float)(anchor.NormalizedX-.5)*size.X,
                    -(float)(anchor.NormalizedY-.5)*size.Y,0),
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
        ResetView();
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
        else if(input is InputEventMouseButton {Pressed:true} button&&
            button.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
        {
            var distance=Math.Clamp(_camera.Position.Z+(button.ButtonIndex==MouseButton.WheelUp?-.2f:.2f),1.4f,6f);
            _camera.Position=new Vector3(0,0,distance);
            Root.AcceptEvent();
        }
    }

    private static bool Valid(double value)=>double.IsFinite(value)&&value>0;
}
