using Godot;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;
using RandomDungeonFighter.Godot.UI.Controls;

namespace RandomDungeonFighter.Godot.UI.Screens;

/// <summary>Existing screen extension, using common slider widgets rather than
/// a separate monster screen. Geometry is supplied by the application host.</summary>
public sealed class MonsterGenerationControls
{
    public VBoxContainer General {get;}=GameControls.Stack(6);
    public VBoxContainer Anatomy {get;}=GameControls.Stack(6);
    public VBoxContainer Attachments=>_attachments.Root;
    public VBoxContainer Pose {get;}=GameControls.Stack(6);
    private readonly Func<HumanoidMonsterParameters,string> _apply;
    private readonly OptionButton _preset=new(){Name="HumanoidSpeciesPreset"};
    private readonly OptionButton _profile;
    private readonly LimbTopologyControls _left=new("Left limbs"),_right=new("Right limbs");
    private readonly MonsterAttachmentControls _attachments=new();
    private readonly BodySliderGroup _shape=new(new[]{"Overall height","Overall bulk","Upper-body mass","Hunch","Arm length",
        "Forearm mass","Hand mass","Leg mass","Foot mass","Skull width","Skull length","Brow ridge","Jaw projection",
        "Muzzle","Ear point"}.Select(n=>new BodySliderSpec(n)));
    private readonly BodySliderGroup _pose=new(new[]{new BodySliderSpec("Tail swing",-45,45,0,1),new BodySliderSpec("Toe support flex",-35,35,0,1)});
    private readonly Label _status=GameControls.Text("",14,GameTheme.Muted);
    private readonly CreaturePreset[] _presets=CreaturePresets.Available.Where(p=>p.Topology==CreatureTopology.Humanoid).ToArray();
    private CreatureGenerationIdentity _identity=new(42);
    private readonly Dictionary<CreatureSeedStream,(CheckBox Enable,SpinBox Seed)> _overrides=new();
    private bool _editing,_active=true;
    public event Action<HumanoidMonsterParameters>? PresetApplied;

    public MonsterGenerationControls(Func<HumanoidMonsterParameters,string> apply,Action<float,float> pose)
    {
        _apply=apply;General.AddChild(GameControls.Text("Humanoid species preset",16));
        foreach(var p in _presets)_preset.AddItem(p.DisplayName);
        General.AddChild(_preset);AddSeedControls();General.AddChild(_status);_status.AutowrapMode=TextServer.AutowrapMode.WordSmart;
        _preset.ItemSelected+=_=>LoadPreset(false,_identity.MasterSeed);
        _profile=CreatureControlChoices.EnumChoice<HumanoidMorphologyProfile>(Anatomy,"Morphology profile");
        Anatomy.AddChild(_shape.Root);Anatomy.AddChild(_left.Root);Anatomy.AddChild(_right.Root);
        Anatomy.AddChild(GameControls.ActionButton("Mirror left limb anatomy to right",()=>{_right.Set(_left.Value);Refresh();}));
        Anatomy.AddChild(GameControls.ActionButton("Reset extended anatomy",()=>{SetAnatomy(HumanoidAnatomy.Human,FantasyHumanoidMorph.Neutral);Refresh();}));
        _profile.ItemSelected+=_=>{UpdateProfile();Refresh();};
        _shape.Changed+=Refresh;_left.Changed+=Refresh;_right.Changed+=Refresh;_attachments.Changed+=Refresh;
        Pose.AddChild(GameControls.Text("Additional anatomy joints",19,GameTheme.Gold));Pose.AddChild(_pose.Root);
        _pose.Changed+=()=>{if(_active&&!_editing){var v=_pose.Values;pose(v[0],v[1]);}};
        Pose.AddChild(GameControls.ActionButton("Reset tail and toe pose",()=>{_pose.Set([0,0]);pose(0,0);}));
        UpdateProfile();
    }

    public void Activate(bool active){_active=active;General.Visible=active;Pose.Visible=active;}
    public void GenerateFromSeed(int seed)=>LoadPreset(true,seed);

    private HumanoidMonsterParameters Options()
    {
        var profile=(HumanoidMorphologyProfile)_profile.GetSelectedId();var v=_shape.Values;
        var anatomy=profile==HumanoidMorphologyProfile.Human?HumanoidAnatomy.Human:new(profile,_left.Value,_right.Value);
        var shape=profile==HumanoidMorphologyProfile.Human?FantasyHumanoidMorph.Neutral:
            new FantasyHumanoidMorph(v[0],v[1],v[2],v[3],v[4],v[5],v[6],v[7],v[8],v[9],v[10],v[11],v[12],v[13],v[14]);
        return HumanoidMonsterParameters.Human with {Anatomy=anatomy,Shape=shape,Attachments=_attachments.Value,Identity=_identity};
    }

    private void LoadPreset(bool seeded,int seed)
    {
        _identity=new CreatureGenerationIdentity(seed,new CreatureSeedOverrides(Override(CreatureSeedStream.Morphology),
            Override(CreatureSeedStream.Attachments),Override(CreatureSeedStream.Surface),Override(CreatureSeedStream.Hair),Override(CreatureSeedStream.Material)));
        var id=_presets[_preset.Selected].Id;
        var p=seeded?HumanoidMonsterPresets.FromSeed(id,_identity):HumanoidMonsterPresets.Create(id,_identity);
        SetAnatomy(p.Anatomy,p.Shape);_attachments.Set(p.Attachments);
        PresetApplied?.Invoke(p);Refresh();
    }
    private void AddSeedControls()
    {
        General.AddChild(GameControls.Text("Optional seed overrides (apply on preset or Generate from seed)",14,GameTheme.Muted));
        foreach(var stream in Enum.GetValues<CreatureSeedStream>())
        {
            var row=new HBoxContainer();var enable=new CheckBox{Text=stream.ToString()};
            var seed=new SpinBox{MinValue=int.MinValue,MaxValue=int.MaxValue,Step=1,Value=42,Editable=false};
            row.AddChild(enable);row.AddChild(seed);General.AddChild(row);
            enable.Toggled+=on=>seed.Editable=on;
            _overrides.Add(stream,(enable,seed));
        }
    }
    private int? Override(CreatureSeedStream stream)
    {
        var pair=_overrides[stream];return pair.Enable.ButtonPressed?(int)pair.Seed.Value:null;
    }

    private void SetAnatomy(HumanoidAnatomy a,FantasyHumanoidMorph s)
    {
        _editing=true;
        try
        {
            _profile.Select((int)a.Profile);_left.Set(a.Left);_right.Set(a.Right);
            _shape.Set([s.Height,s.Bulk,s.UpperBody,s.Hunch,s.ArmLength,s.ForearmMass,s.HandMass,s.LegMass,s.FootMass,
                s.SkullWidth,s.SkullLength,s.Brow,s.Jaw,s.Muzzle,s.EarPoint]);UpdateProfile();
        }
        finally{_editing=false;}
    }
    private void UpdateProfile()
    {
        var fantasy=_profile.GetSelectedId()==(int)HumanoidMorphologyProfile.Fantasy;
        _shape.Root.Visible=fantasy;_left.Root.Visible=fantasy;_right.Root.Visible=fantasy;
    }
    private void Refresh()
    {
        if(!_active||_editing)return;
        try{_status.Text=_apply(Options());}
        catch(Exception ex){_status.Text=ex.Message;GD.PushWarning(ex.ToString());}
    }
}
