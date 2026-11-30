using Godot;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.Godot.GraphicsEngine.World;

namespace RandomDungeonFighter.Godot.GraphicsEngine.Creatures;

/// <summary>Isolated actual-anatomy preview. Diagnostic offsets and hidden
/// meshes never enter the authoritative combat snapshot or mutate anatomy.</summary>
public sealed class LimbInspectionPreview
{
    private readonly PrimitiveCreatureRig _rig;
    private readonly CreatureRigLayout _layout;
    private readonly CreaturePosePlayer _player;
    private readonly GripAssessmentService _grips=new();
    private readonly Camera3D _camera=new(){Position=new Vector3(0,0,3),Current=true,Fov=42};
    private readonly Node3D _orbit=new();
    private readonly Dictionary<EntityId,(float Rotation,float Pitch,float Roll)> _offsets=new();
    private readonly HashSet<EntityId> _hidden=new();
    private readonly CreatureEntity _creature;
    private readonly SpeciesDefinition? _species;
    private readonly Func<EntityId,ItemInstance?> _items;
    public SubViewportContainer Root {get;}=new(){Stretch=true,CustomMinimumSize=new Vector2(360,220)};
    public IReadOnlyList<RigPart> Parts=>_layout.Parts;
    public EntityId? Selection {get;set;}
    public string Playback {get;set;}="Rest";
    public float Speed {get;set;}=9f;
    private float _phase;
    private bool _hideHeadTorso;

    public LimbInspectionPreview(CreatureEntity creature,SpeciesDefinition? species,TerrainMaterialPalette palette,
        Func<EntityId,ItemInstance?> items)
    {
        _creature=creature;_species=species;_items=items;
        _layout=CreatureRigLayout.Build(creature.BodyParts);
        _player=new CreaturePosePlayer(_layout);
        _rig=new PrimitiveCreatureRig(creature,palette,species,items);
        var viewport=new SubViewport{Size=new Vector2I(480,300),OwnWorld3D=true,RenderTargetUpdateMode=SubViewport.UpdateMode.WhenVisible};
        Root.AddChild(viewport);
        var world=new Node3D();viewport.AddChild(world);world.AddChild(_camera);
        world.AddChild(_orbit);_orbit.AddChild(_rig.Root);
        _rig.Place(Vector3.Zero,Vector3.Up,Vector3.Back,1.6f);
        world.AddChild(new DirectionalLight3D{RotationDegrees=new Vector3(-35,-35,0),LightEnergy=1.4f});
        world.AddChild(new WorldEnvironment{Environment=new global::Godot.Environment{
            BackgroundMode=global::Godot.Environment.BGMode.Color,BackgroundColor=new Color(.08f,.1f,.14f),
            AmbientLightSource=global::Godot.Environment.AmbientSource.Color,AmbientLightColor=Colors.White,AmbientLightEnergy=.6f}});
        Root.GuiInput+=input=>
        {
            if(input is InputEventMouseMotion motion&&(motion.ButtonMask&MouseButtonMask.Left)!=0)
            {_orbit.RotateY(motion.Relative.X*.01f);_orbit.RotateX(motion.Relative.Y*.01f);Root.AcceptEvent();}
        };
        Refresh(0);
    }

    public void Step(int axis,int direction)
    {
        if(Selection is not { } id||!Parts.Any(p=>p.Part.ComponentId==id))return;
        var (r,p,roll)=_offsets.GetValueOrDefault(id);
        var step=direction*MathF.PI/36;
        if(axis==0)r+=step;else if(axis==1)p+=step;else if(axis==2)roll+=step;
        _offsets[id]=(r,p,roll);Refresh(0);
    }
    public void ResetSelected(){if(Selection is { } id){_offsets.Remove(id);_hidden.Remove(id);}Refresh(0);}
    public void ResetAll(){_offsets.Clear();_hidden.Clear();_hideHeadTorso=false;_phase=0;Refresh(0);}
    public void ToggleSelected(){if(Selection is { } id&&!_hidden.Add(id))_hidden.Remove(id);Refresh(0);}
    public void ToggleHeadTorso(){_hideHeadTorso=!_hideHeadTorso;Refresh(0);}

    public void Refresh(float seconds)
    {
        _phase=(_phase+Math.Max(0,seconds))%1;
        var walking=Playback=="Walk";var jumping=Playback=="Jump";var swinging=Playback=="Swing";
        var grip=swinging?_grips.AssessEquipped(_creature,_items):null;
        int? kick=Playback=="Kick left"?0:Playback=="Kick right"?1:null;
        var pose=Playback=="Rest"?new AnimationPose():_player.Step(new CreatureMotionFrame(seconds,
            walking?Speed:0,!jumping,jumping?_phase:null,swinging?_phase:null,
            kick,kick.HasValue?_phase:null,Playback=="Nod"?_phase:null),grip);
        foreach(var part in Parts)
        {
            if(!_offsets.TryGetValue(part.Part.ComponentId,out var d))continue;
            pose.TryGetPartPose(part.Part.PartType,part.PoseIndex,out var sample);
            pose.SetPartPose(part.Part.PartType,part.PoseIndex,sample.RotationRadians+d.Rotation,sample.OffsetX,sample.OffsetY,
                sample.PitchRadians+d.Pitch,sample.YawRadians,sample.RollRadians+d.Roll);
        }
        var snapshot=PhysicalRigSnapshot.Create(_creature,_layout,_species,pose);
        _rig.ApplySnapshot(snapshot);
        foreach(var part in Parts)
            _rig.SetInspectionMeshVisible(part.Part.ComponentId,!_hidden.Contains(part.Part.ComponentId)&&
                !(_hideHeadTorso&&part.Part.PartType is BodyPartType.Head or BodyPartType.Torso));
    }
}
