using Godot;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.Godot.GraphicsEngine.World;

namespace RandomDungeonFighter.Godot.GraphicsEngine.Creatures;

/// <summary>Read-only anatomy viewport using the same canonical rig as gameplay.
/// Organ placements are illustrative within the recorded parent, not collision geometry.</summary>
public sealed class AnatomyInspectionPreview
{
    private readonly PrimitiveCreatureRig _rig;
    private readonly Camera3D _camera=new(){Position=new Vector3(0,0,3),Current=true,Fov=42};
    private readonly Node3D _orbit=new();
    private readonly SubViewport _viewport=new(){Size=new Vector2I(420,540),OwnWorld3D=true,
        RenderTargetUpdateMode=SubViewport.UpdateMode.WhenVisible};
    private readonly Func<BodyPartComponent,Color> _tone;
    private readonly Action<BodyPartComponent> _select;
    private readonly bool _organs;
    private readonly List<(BodyPartComponent Part,MeshInstance3D Mesh,StandardMaterial3D Material)> _organMeshes=new();
    private BodyPartComponent? _selected;
    private bool _pressed;
    private float _dragDistance;
    private float _yaw,_pitch;

    public SubViewportContainer Root {get;}=new(){Stretch=true,CustomMinimumSize=new Vector2(280,300),
        SizeFlagsVertical=Control.SizeFlags.ExpandFill,MouseFilter=Control.MouseFilterEnum.Stop};

    public AnatomyInspectionPreview(CreatureEntity creature,SpeciesDefinition? species,TerrainMaterialPalette palette,
        Func<EntityId,ItemInstance?> items,bool organs,Func<BodyPartComponent,Color> tone,
        Action<BodyPartComponent> select)
    {
        _tone=tone;_select=select;_organs=organs;
        _rig=new PrimitiveCreatureRig(creature,palette,species,items){ShowEquipment=false};
        Root.AddChild(_viewport);
        var world=new Node3D();_viewport.AddChild(world);
        world.AddChild(_camera);world.AddChild(_orbit);_orbit.AddChild(_rig.Root);
        _rig.Place(Vector3.Zero,Vector3.Up,Vector3.Back,1.6f);
        world.AddChild(new DirectionalLight3D{RotationDegrees=new Vector3(-30,-30,0),LightEnergy=.8f});
        world.AddChild(new WorldEnvironment{Environment=new global::Godot.Environment
        {
            BackgroundMode=global::Godot.Environment.BGMode.Color,BackgroundColor=new Color(.085f,.10f,.115f),
            AmbientLightSource=global::Godot.Environment.AmbientSource.Color,
            AmbientLightColor=Colors.White,AmbientLightEnergy=.65f
        }});
        _rig.ApplyPose(null);
        if(organs)BuildOrgans(creature);
        RefreshColors();
        Root.GuiInput+=HandleInput;
    }

    private void BuildOrgans(CreatureEntity creature)
    {
        var meshes=_rig.InspectionMeshes.ToDictionary(x=>x.Part.ComponentId.Value,x=>x.Mesh);
        foreach(var group in creature.BodyParts.Where(p=>p.IsOrgan).GroupBy(p=>p.ParentBodyPartId))
        {
            if(group.Key is not { } parentId||!meshes.TryGetValue(parentId,out var parent))continue;
            var parts=group.ToArray();
            var columns=Math.Min(2,parts.Length);var rows=(parts.Length+columns-1)/columns;
            for(var i=0;i<parts.Length;i++)
            {
                var part=parts[i];var col=i%columns;var row=i/columns;
                var material=new StandardMaterial3D{AlbedoColor=_tone(part),Roughness=.85f};
                var mesh=new MeshInstance3D
                {
                    Mesh=new SphereMesh{Radius=.5f,Height=1,RadialSegments=16,Rings=8},
                    MaterialOverride=material,
                    Position=parent.Position+new Vector3(
                        ((col+.5f)/columns-.5f)*parent.Scale.X*.9f,
                        (.5f-(row+.5f)/rows)*parent.Scale.Y*.85f,
                        parent.Scale.Z*.48f),
                    Scale=new Vector3(parent.Scale.X*.72f/columns,parent.Scale.Y*.75f/rows,
                        parent.Scale.Z*.55f)
                };
                parent.GetParent().AddChild(mesh);
                _organMeshes.Add((part,mesh,material));
            }
        }
    }

    public void SetSelection(BodyPartComponent? selected)
    {
        _selected=selected;RefreshColors();
    }

    public void SetEquipmentVisible(bool visible)
    {
        _rig.ShowEquipment=visible&&!_organs;
        _rig.ApplyPose(null);RefreshColors();
    }

    public void ResetView()
    {
        _yaw=_pitch=0;_orbit.Rotation=Vector3.Zero;_camera.Fov=42;
    }

    private void RefreshColors()
    {
        foreach(var (part,_) in _rig.InspectionMeshes)
        {
            var color=_organs?new Color(.32f,.41f,.43f,.22f):_tone(part);
            _rig.SetInspectionColor(part.ComponentId,color,!_organs&&ReferenceEquals(part,_selected));
        }
        foreach(var (part,_,material) in _organMeshes)
        {
            material.AlbedoColor=_tone(part);
            material.EmissionEnabled=ReferenceEquals(part,_selected);
            material.Emission=new Color(.75f,.48f,.12f);
            material.EmissionEnergyMultiplier=.45f;
        }
    }

    private void HandleInput(InputEvent input)
    {
        if(input is InputEventMouseMotion motion&&_pressed)
        {
            _dragDistance+=motion.Relative.Length();
            if(_dragDistance>4)
            {
                _yaw+=motion.Relative.X*.01f;
                _pitch=Math.Clamp(_pitch+motion.Relative.Y*.01f,-1.3f,1.3f);
                _orbit.Rotation=new Vector3(_pitch,_yaw,0);
            }
            Root.AcceptEvent();return;
        }
        if(input is not InputEventMouseButton mouse)return;
        if(mouse.ButtonIndex==MouseButton.Left)
        {
            if(mouse.Pressed){_pressed=true;_dragDistance=0;}
            else
            {
                if(_pressed&&_dragDistance<=4&&Pick(mouse.Position) is { } selected)_select(selected);
                _pressed=false;
            }
            Root.AcceptEvent();
        }
        else if(mouse.Pressed&&mouse.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
        {
            _camera.Fov=Math.Clamp(_camera.Fov+(mouse.ButtonIndex==MouseButton.WheelUp?-4:4),22,65);
            Root.AcceptEvent();
        }
    }

    private BodyPartComponent? Pick(Vector2 cursor)
    {
        if(Root.Size.X<=0||Root.Size.Y<=0)return null;
        var point=new Vector2(cursor.X*_viewport.Size.X/Root.Size.X,cursor.Y*_viewport.Size.Y/Root.Size.Y);
        var origin=_camera.ProjectRayOrigin(point);var direction=_camera.ProjectRayNormal(point);
        var candidates=_organs?_organMeshes.Select(x=>(x.Part,x.Mesh)):_rig.InspectionMeshes;
        BodyPartComponent? best=null;var distance=float.PositiveInfinity;
        foreach(var (part,mesh) in candidates)
        {
            if(!mesh.IsVisibleInTree())continue;
            var inverse=mesh.GlobalTransform.AffineInverse();
            var o=inverse*origin;var d=inverse.Basis*direction;
            var hit=_organs?AnatomyInspectionRay.IntersectUnit(o,d,true):
                AnatomyInspectionRay.IntersectUnit(o,d,part.PartType);
            if(hit is not { } t||t>=distance)continue;
            best=part;distance=t;
        }
        return best;
    }
}
