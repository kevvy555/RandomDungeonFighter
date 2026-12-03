using Godot;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;
using RandomDungeonFighter.Godot.UI.Controls;

namespace RandomDungeonFighter.Godot.UI.Screens;

/// <summary>Only arachnid-specific parameters; shared slider, paired editing
/// and screen controls retain their existing implementations.</summary>
public sealed class ArachnidGenerationControls
{
    public VBoxContainer Root {get;}=GameControls.Stack(6);
    public VBoxContainer PoseRoot {get;}=GameControls.Stack(6);
    public VBoxContainer General {get;}=GameControls.Stack(6);
    private readonly Func<ArachnidParameters,string> _apply;
    private readonly Action<ArachnidMotion,float,ArachnidJointPose,ArachnidJointPose> _pose;
    private readonly BodySliderGroup _body,_face;
    private readonly PairedBodySliders _legs,_joints;
    private readonly SpinBox _pairs=new(){MinValue=2,MaxValue=8,Step=1,Value=4};
    private readonly SpinBox _eyes=new(){MinValue=0,MaxValue=8,Step=2,Value=8};
    private readonly CheckBox _palps=new(){Text="Pedipalps",ButtonPressed=true};
    private readonly OptionButton _preset=new(),_motion=new();
    private readonly Label _status=GameControls.Text("",14,GameTheme.Muted);
    private readonly CheckBox _play=new(){Text="Play motion"};
    private bool _editing;
    private float _elapsed;
    public bool Active {get;private set;}
    public event Action<CreatureTopology>? TopologyChanged;
    public event Action<bool>? FurPreset;

    public ArachnidGenerationControls(Func<ArachnidParameters,string> apply,
        Action<ArachnidMotion,float,ArachnidJointPose,ArachnidJointPose> pose,Action<bool> skeleton)
    {
        _apply=apply;_pose=pose;
        foreach(var preset in CreaturePresets.Available.Where(p=>p.Topology.Plan==CreatureTopology.Arachnid.Plan))
            _preset.AddItem(preset.DisplayName);
        General.AddChild(GameControls.Text("Arachnid species preset",16));General.AddChild(_preset);
        var presets=CreaturePresets.Available.Where(p=>p.Topology.Plan==CreatureTopology.Arachnid.Plan).ToArray();
        _preset.ItemSelected+=i=>
        {
            var id=presets[(int)i].Id;Set(ArachnidPresets.Create(id));FurPreset?.Invoke(id=="hairy-spider");
        };
        General.AddChild(GameControls.ActionButton("Reset arachnid morphology",()=>Set(ArachnidParameters.Neutral)));
        var showBones=new CheckBox{Text="Show skeleton"};General.AddChild(showBones);showBones.Toggled+=value=>skeleton(value);
        General.AddChild(_status);_status.AutowrapMode=TextServer.AutowrapMode.WordSmart;
        Root.AddChild(GameControls.Text("Body structure",19,GameTheme.Gold));
        Root.AddChild(GameControls.Text("Walking leg pairs (2-8)",14));Root.AddChild(_pairs);
        Root.AddChild(GameControls.Text("Eye count (0-8, paired)",14));Root.AddChild(_eyes);Root.AddChild(_palps);
        _body=new(Specs("Carapace length","Carapace width","Carapace height","Abdomen length",
            "Abdomen width","Abdomen height","Abdomen roundness","Leg spacing"));
        _legs=new(Specs("Leg length","Leg thickness","Leg spread","Leg rise","Coxa","Trochanter",
            "Femur","Patella","Tibia","Metatarsus","Tarsus"));
        _face=new(Specs("Eye size","Eye spacing","Eye height","Fang length","Fang thickness","Fang curvature",
            "Pedipalp length","Pedipalp thickness"));
        Root.AddChild(GameControls.Text("Body morphology",19,GameTheme.Gold));Root.AddChild(_body.Root);
        Root.AddChild(GameControls.Text("Walking legs",19,GameTheme.Gold));Root.AddChild(_legs.Root);
        Root.AddChild(GameControls.Text("Eyes and mouthparts",19,GameTheme.Gold));Root.AddChild(_face.Root);
        _body.Changed+=Refresh;_legs.Changed+=Refresh;_face.Changed+=Refresh;
        _pairs.ValueChanged+=_=>StructureChanged();_eyes.ValueChanged+=_=>StructureChanged();_palps.Toggled+=_=>StructureChanged();
        _joints=new(new[]{"Swing","Lift","Flex","Fang spread"}.Select(n=>new BodySliderSpec(n,-45,45,0,1)));
        foreach(var m in Enum.GetValues<ArachnidMotion>())_motion.AddItem(m.ToString(),(int)m);
        PoseRoot.AddChild(_motion);PoseRoot.AddChild(_joints.Root);PoseRoot.AddChild(_play);
        var timer=new global::Godot.Timer{WaitTime=1.0/15};PoseRoot.AddChild(timer);
        _motion.ItemSelected+=_=>{_elapsed=0;RefreshPose();};_joints.Changed+=RefreshPose;
        _play.Toggled+=on=>{if(on)timer.Start();else timer.Stop();};
        timer.Timeout+=()=>{if(Active&&PoseRoot.IsVisibleInTree()){_elapsed+=(float)timer.WaitTime;RefreshPose();}};
        PoseRoot.AddChild(GameControls.ActionButton("Reset pose",()=>{_play.ButtonPressed=false;_motion.Select(0);
            _joints.Set(new float[4],new float[4]);_elapsed=0;RefreshPose();}));
    }

    public CreatureTopology Topology=>CreatureTopology.Arachnid with {LegPairs=(int)_pairs.Value,
        EyeCount=(int)_eyes.Value,Pedipalps=_palps.ButtonPressed};

    public ArachnidParameters Parameters
    {
        get
        {
            var b=_body.Values;var f=_face.Values;
            return new(Topology,new(b[0],b[1],b[2],b[3],b[4],b[5],b[6],b[7]),
                Leg(_legs.Left),Leg(_legs.Right),new(f[0],f[1],f[2],f[3],f[4],f[5],f[6],f[7]));
        }
    }

    public void Activate(bool active)
    {
        Active=active;General.Visible=active;PoseRoot.Visible=active;
        if(active){Refresh();TopologyChanged?.Invoke(Topology);RefreshPose();}
    }
    public void GenerateFromSeed(int seed)=>Set(ArachnidPresets.FromSeed(seed,Topology));
    private void Set(ArachnidParameters p)
    {
        _editing=true;
        try
        {
            _pairs.Value=p.Topology.LegPairs;_eyes.Value=p.Topology.EyeCount;_palps.ButtonPressed=p.Topology.Pedipalps;
            var b=p.Body;var f=p.Face;
            _body.Set([b.CarapaceLength,b.CarapaceWidth,b.CarapaceHeight,b.AbdomenLength,b.AbdomenWidth,b.AbdomenHeight,b.AbdomenRoundness,b.LegSpacing]);
            _face.Set([f.EyeSize,f.EyeSpacing,f.EyeHeight,f.FangLength,f.FangThickness,f.FangCurvature,f.PedipalpLength,f.PedipalpThickness]);
            _legs.Set(LegValues(p.Left),LegValues(p.Right));
        }
        finally{_editing=false;}
        StructureChanged();
    }
    private void StructureChanged(){if(_editing)return;Refresh();TopologyChanged?.Invoke(Topology);}
    private void Refresh()
    {
        if(!Active||_editing)return;
        try{_status.Text=_apply(Parameters);}
        catch(Exception e){_status.Text=e.Message;GD.PushWarning(e.ToString());}
    }
    private void RefreshPose()
    {
        if(!Active||_editing)return;
        try{_pose((ArachnidMotion)_motion.GetSelectedId(),_elapsed,Joint(_joints.Left),Joint(_joints.Right));}
        catch(Exception e){_status.Text=e.Message;GD.PushWarning(e.ToString());}
    }
    private static IEnumerable<BodySliderSpec> Specs(params string[] names)=>names.Select(n=>new BodySliderSpec(n));
    private static ArachnidLegMorph Leg(float[] v)=>new(v[0],v[1],v[2],v[3],v[4],v[5],v[6],v[7],v[8],v[9],v[10]);
    private static float[] LegValues(ArachnidLegMorph p)=>[p.Length,p.Thickness,p.Spread,p.Rise,p.Coxa,p.Trochanter,
        p.Femur,p.Patella,p.Tibia,p.Metatarsus,p.Tarsus];
    private static ArachnidJointPose Joint(float[] v)=>new(v[0],v[1],v[2],v[3]);
}
