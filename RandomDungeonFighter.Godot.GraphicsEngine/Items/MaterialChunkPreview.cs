using Godot;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.Godot.GraphicsEngine.World;

namespace RandomDungeonFighter.Godot.GraphicsEngine.Items;

/// <summary>Displays the cubic physical chunk used by ResourceChunkService.
/// Framing is normalized for readability; the exact physical side length is shown.</summary>
public sealed class MaterialChunkPreview
{
    private readonly IDefinitionStore _definitions;
    private readonly TerrainMaterialPalette _palette;
    private readonly MeshInstance3D _mesh=new(){Mesh=new BoxMesh{Size=Vector3.One},Visible=false};
    private readonly StandardMaterial3D _material=new();
    private readonly Camera3D _camera=new(){Position=new Vector3(0,0,3),Current=true,Fov=45};
    private readonly SubViewportContainer _view=new(){Stretch=true,CustomMinimumSize=new Vector2(280,230),SizeFlagsVertical=Control.SizeFlags.ExpandFill};
    private readonly Label _dimensions=new(){HorizontalAlignment=HorizontalAlignment.Center};
    public VBoxContainer Root {get;}=new(){SizeFlagsVertical=Control.SizeFlags.ExpandFill};
    public MaterialChunkPreview(IDefinitionStore definitions,TerrainMaterialPalette palette)
    {
        _definitions=definitions;_palette=palette;
        Root.AddChild(_view);Root.AddChild(_dimensions);
        var viewport=new SubViewport{Size=new Vector2I(400,300),OwnWorld3D=true,
            RenderTargetUpdateMode=SubViewport.UpdateMode.Always};
        _view.AddChild(viewport);
        var world=new Node3D();viewport.AddChild(world);
        world.AddChild(_camera);world.AddChild(_mesh);
        world.AddChild(new DirectionalLight3D{RotationDegrees=new Vector3(-30,-30,0),LightEnergy=1.3f});
        world.AddChild(new WorldEnvironment{Environment=new global::Godot.Environment
        {
            BackgroundMode=global::Godot.Environment.BGMode.Color,BackgroundColor=new Color(.08f,.1f,.14f),
            AmbientLightSource=global::Godot.Environment.AmbientSource.Color,AmbientLightColor=Colors.White,AmbientLightEnergy=.5f
        }});
        _mesh.MaterialOverride=_material;_mesh.Rotation=new Vector3(-.3f,.55f,0);
        _view.GuiInput+=Input;
    }
    public void Show(DefinitionId? id,double mass)
    {
        _mesh.Visible=false;_dimensions.Text="";
        if(id is not { } material||!double.IsFinite(mass)||mass<=0)return;
        var def=_definitions.GetAllMaterials().FirstOrDefault(m=>m.Id==material);
        if(def is null||!double.IsFinite(def.BaseProps.Density)||def.BaseProps.Density<=0)return;
        var side=Math.Cbrt(mass/def.BaseProps.Density);
        _mesh.Mesh=new BoxMesh{Size=Vector3.One};
        _material.AlbedoColor=_palette.GetColor(material);
        _dimensions.Text=$"Equivalent cube: {side:G4} m per side (view normalized)";
        _mesh.Visible=true;
    }
    /// <summary>Display an actual carried object's proportions with normalized framing.</summary>
    public void ShowPhysical(DefinitionId material,double width,double height,double depth)
    {
        _mesh.Visible=false;_dimensions.Text="";
        if(!double.IsFinite(width)||!double.IsFinite(height)||!double.IsFinite(depth)||
            width<=0||height<=0||depth<=0)return;
        var scale=1/Math.Max(width,Math.Max(height,depth));
        _mesh.Mesh=new BoxMesh{Size=new Vector3((float)(width*scale),(float)(height*scale),(float)(depth*scale))};
        _material.AlbedoColor=_palette.GetColor(material);
        _dimensions.Text=$"{width:G3} x {height:G3} x {depth:G3} m (view normalized)";
        _mesh.Visible=true;
    }

    private void Input(InputEvent input)
    {
        if(input is InputEventMouseMotion motion&&(motion.ButtonMask&MouseButtonMask.Left)!=0)
        {
            _mesh.RotateY(motion.Relative.X*.01f);_mesh.RotateX(motion.Relative.Y*.01f);
            _view.AcceptEvent();
        }
        else if(input is InputEventMouseButton{Pressed:true} b&&b.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
        {
            var p=_camera.Position;p.Z=Math.Clamp(p.Z+(b.ButtonIndex==MouseButton.WheelUp?-.2f:.2f),1.5f,6);
            _camera.Position=p;_view.AcceptEvent();
        }
    }
}
