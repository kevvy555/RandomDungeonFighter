using Godot;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;
using RandomDungeonFighter.Godot.UI.Controls;
using N=System.Numerics.Vector3;

namespace RandomDungeonFighter.Godot.UI.Screens;

/// <summary>Snake-specific presentation state; existing shared slider and
/// noise controls drive pure Core parameters and injected native preview.</summary>
public sealed class SerpentineGenerationControls
{
    public VBoxContainer General {get;}=GameControls.Stack(6);
    public IReadOnlyList<(string Name,Control Panel)> Tabs {get;}
    private readonly VBoxContainer _body=GameControls.Stack(6),_head=GameControls.Stack(6),
        _skin=GameControls.Stack(6),_extras=GameControls.Stack(6),_poseRoot=GameControls.Stack(6);
    private readonly Func<SerpentineParameters,string> _apply;
    private readonly Action<SerpentineMotion,float,float,float,float> _pose;
    private readonly BodySliderGroup _bodyValues,_headValues,_skinValues,_extraValues,_poseValues;
    private readonly OptionButton _preset,_detail,_headShape,_pupil,_scale,_pattern,_motion;
    private readonly SpinBox _bones,_teeth,_spikes;
    private readonly CheckBox _fangs,_tongue,_belly,_horns,_spikeToggle,_crest,_fins,_rattle,_hood,_play;
    private readonly ColorPickerButton _primary,_secondary,_bellyColour;
    private readonly SurfaceNoiseControls _noise=new();
    private readonly SurfaceMaterialControls _sharedMaterials=new();
    private readonly CheckBox _useSharedMaterials;
    private readonly Label _status=GameControls.Text("",14,GameTheme.Muted);
    private readonly global::Godot.Timer _timer=new(){WaitTime=1.0/30};
    private CreatureGenerationIdentity _identity=new(0);
    private bool _editing;
    private float _elapsed;
    public bool Active {get;private set;}

    public SerpentineGenerationControls(Func<SerpentineParameters,string> apply,
        Action<SerpentineMotion,float,float,float,float> pose,Action<bool> skeleton)
    {
        _apply=apply;_pose=pose;
        Tabs=new (string,Control)[]{("Snake Body",_body),("Snake Head",_head),("Snake Skin",_skin),("Snake Extras",_extras),("Snake Pose",_poseRoot)};
        _preset=CreatureControlChoices.EnumChoice<SerpentinePreset>(General,"Snake species preset");_preset.Name="SerpentineSpeciesPreset";
        _preset.ItemSelected+=_=>Set(SerpentinePresets.Create((SerpentinePreset)_preset.GetSelectedId()) with {Identity=_identity});
        General.AddChild(GameControls.ActionButton("Reset snake morphology",()=>Set(SerpentinePresets.Create((SerpentinePreset)_preset.GetSelectedId()))));
        var showBones=Toggle(General,"Show snake skeleton",false);
        showBones.Toggled+=value=>skeleton(value);
        _status.AutowrapMode=TextServer.AutowrapMode.WordSmart;General.AddChild(_status);

        _bodyValues=new(new BodySliderSpec[]{
            new("Length (m)",.5f,15,4,.05f),new("Width / length",.01f,.35f,.09f,.001f),
            new("Height / length",.01f,.35f,.075f,.001f),new("Neck fraction",.05f,.3f,.15f),
            new("Neck thickness",.15f,1,.55f),new("Tail fraction",.08f,.6f,.3f),
            new("Tail taper",.5f,3,1.5f),new("Girth along main body",0,1,.45f),
            new("Belly flattening",0,.65f,.25f)});
        _body.AddChild(_bodyValues.Root);_bones=CreatureControlChoices.Number(_body,"Spinal bones",8,64,32);
        _detail=CreatureControlChoices.EnumChoice<SerpentineDetail>(_body,"Mesh resolution");
        _headShape=CreatureControlChoices.EnumChoice<SerpentineHeadShape>(_head,"Head profile");
        _pupil=CreatureControlChoices.EnumChoice<SerpentinePupil>(_head,"Pupil shape");
        _headValues=new(new[]{"Skull length","Skull width","Skull height","Snout","Eye size","Eye spacing","Eye height",
            "Nostril size","Jaw length","Jaw thickness","Tooth length","Fang length","Tongue length","Fork width"}.Select(n=>new BodySliderSpec(n)));
        _head.AddChild(_headValues.Root);_teeth=CreatureControlChoices.Number(_head,"Tooth pairs",0,16,6);
        _fangs=Toggle(_head,"Fangs",true);_tongue=Toggle(_head,"Forked tongue",true);

        _scale=CreatureControlChoices.EnumChoice<SerpentineScaleShape>(_skin,"Scale profile");
        _pattern=CreatureControlChoices.EnumChoice<SerpentinePattern>(_skin,"Pigmentation");
        _skinValues=new(new BodySliderSpec[]{new("Scale size (m)",.005f,.5f,.055f,.005f),new("Scale relief",0,1,.4f),
            new("Scale overlap",0,1,.25f),new("Roughness",0,1,.53f),new("Emission",0,4,0)});
        _skin.AddChild(_skinValues.Root);
        _belly=Toggle(_skin,"Belly plates",true);
        _primary=Colour(_skin,"Primary colour");_secondary=Colour(_skin,"Pattern colour");_bellyColour=Colour(_skin,"Belly colour");
        _useSharedMaterials=Toggle(_skin,"Use shared regional skin materials",false);
        _sharedMaterials.SetRegions(new[]{"*","SerpentineBody","Head","Jaw","Hood_*","Crest","Fins"});
        _skin.AddChild(_sharedMaterials.Root);_sharedMaterials.Root.Hide();
        _useSharedMaterials.Toggled+=on=>{_sharedMaterials.Root.Visible=on;Refresh();};
        _sharedMaterials.Changed+=Refresh;
        _noise.SetRegions(new[]{"*","SerpentineBody","Head","Jaw","Hood_*"});_skin.AddChild(_noise.Root);

        _horns=Toggle(_extras,"Horns",false);_spikeToggle=Toggle(_extras,"Dorsal spikes",false);
        _crest=Toggle(_extras,"Head crest",false);_fins=Toggle(_extras,"Dorsal fins",false);
        _rattle=Toggle(_extras,"Tail rattle",false);_hood=Toggle(_extras,"Cobra hood",false);
        _spikes=CreatureControlChoices.Number(_extras,"Spike count",0,64,16);
        _extraValues=new(new[]{new BodySliderSpec("Appendage size")});_extras.AddChild(_extraValues.Root);

        _motion=CreatureControlChoices.EnumChoice<SerpentineMotion>(_poseRoot,"Procedural motion");
        _poseValues=new(new BodySliderSpec[]{new("Animation speed",0,3,1),new("Jaw opening (degrees)",0,85,0),
            new("Tongue swing (degrees)",-30,30,0),new("Hood expansion",0,1,1)});
        _poseRoot.AddChild(_poseValues.Root);_play=Toggle(_poseRoot,"Play motion",false);
        _poseRoot.AddChild(_timer);_motion.ItemSelected+=_=>{_elapsed=0;RefreshPose();};
        _poseValues.Changed+=RefreshPose;
        _play.Toggled+=value=>{if(value&&Active)_timer.Start();else _timer.Stop();};
        _timer.Timeout+=()=>{if(Active){_elapsed+=(float)_timer.WaitTime*_poseValues.Values[0];RefreshPose();}};
        _poseRoot.AddChild(GameControls.ActionButton("Reset motion",()=>{_play.ButtonPressed=false;_motion.Select(0);_elapsed=0;_poseValues.Set([1,0,0,1]);RefreshPose();}));

        foreach(var group in new[]{_bodyValues,_headValues,_skinValues,_extraValues})group.Changed+=Refresh;
        foreach(var option in new[]{_detail,_headShape,_pupil,_scale,_pattern})option.ItemSelected+=_=>Refresh();
        foreach(var number in new[]{_bones,_teeth,_spikes})number.ValueChanged+=_=>Refresh();
        foreach(var check in new[]{_fangs,_tongue,_belly,_horns,_spikeToggle,_crest,_fins,_rattle,_hood})check.Toggled+=_=>Refresh();
        foreach(var colour in new[]{_primary,_secondary,_bellyColour})colour.ColorChanged+=_=>Refresh();
        _noise.Changed+=Refresh;
        Set(new SerpentineParameters());_motion.Select((int)SerpentineMotion.Slither);
    }

    public void Activate(bool active)
    {
        Active=active;General.Visible=active;
        if(!active){_timer.Stop();return;}
        Refresh();if(_play.ButtonPressed)_timer.Start();
    }

    public void GenerateFromSeed(int seed)=>Set(SerpentinePresets.FromSeed((SerpentinePreset)_preset.GetSelectedId(),seed));

    private SerpentineParameters Read()
    {
        var b=_bodyValues.Values;var h=_headValues.Values;var s=_skinValues.Values;
        var min=b[3]+.005f;var max=1-b[5]-.005f;
        return new SerpentineParameters
        {
            Identity=_identity,Length=b[0],Width=Math.Clamp(b[0]*b[1],.025f,Math.Min(2,b[0]*.35f)),
            Height=Math.Clamp(b[0]*b[2],.025f,Math.Min(2,b[0]*.35f)),
            NeckFraction=b[3],NeckThickness=b[4],TailFraction=b[5],TailTaper=b[6],GirthPosition=Math.Clamp(min+(max-min)*b[7],min,max),
            BellyFlattening=b[8],SpineBones=(int)_bones.Value,Detail=(SerpentineDetail)_detail.GetSelectedId(),
            Head=new(){Shape=(SerpentineHeadShape)_headShape.GetSelectedId(),Pupil=(SerpentinePupil)_pupil.GetSelectedId(),
                Length=h[0],Width=h[1],Height=h[2],Snout=h[3],EyeSize=h[4],EyeSpacing=h[5],EyeHeight=h[6],NostrilSize=h[7],
                JawLength=h[8],JawThickness=h[9],ToothLength=h[10],FangLength=h[11],TongueLength=h[12],ForkWidth=h[13],
                ToothPairs=(int)_teeth.Value,Fangs=_fangs.ButtonPressed,Tongue=_tongue.ButtonPressed},
            Skin=new(){ScaleShape=(SerpentineScaleShape)_scale.GetSelectedId(),Pattern=(SerpentinePattern)_pattern.GetSelectedId(),
                ScaleSize=s[0],ScaleDepth=s[1],ScaleOverlap=s[2],Roughness=s[3],Emission=s[4],BellyPlates=_belly.ButtonPressed,
                Primary=V(_primary.Color),Secondary=V(_secondary.Color),Belly=V(_bellyColour.Color)},
            Extras=new(_horns.ButtonPressed,_spikeToggle.ButtonPressed,_crest.ButtonPressed,_fins.ButtonPressed,
                _rattle.ButtonPressed,_hood.ButtonPressed,_extraValues.Values[0],(int)_spikes.Value),
            Noise=_noise.Settings,MaterialOverrides=_useSharedMaterials.ButtonPressed?_sharedMaterials.Settings:null
        };
    }

    private void Set(SerpentineParameters p)
    {
        _editing=true;
        try
        {
            _identity=p.Identity;var h=p.Head;var s=p.Skin;var e=p.Extras;
            var min=p.NeckFraction+.005f;var max=1-p.TailFraction-.005f;
            _bodyValues.Set([p.Length,p.Width/p.Length,p.Height/p.Length,p.NeckFraction,p.NeckThickness,p.TailFraction,
                p.TailTaper,(p.GirthPosition-min)/(max-min),p.BellyFlattening]);
            _bones.SetValueNoSignal(p.SpineBones);_detail.Select((int)p.Detail);
            _headShape.Select((int)h.Shape);_pupil.Select((int)h.Pupil);
            _headValues.Set([h.Length,h.Width,h.Height,h.Snout,h.EyeSize,h.EyeSpacing,h.EyeHeight,h.NostrilSize,
                h.JawLength,h.JawThickness,h.ToothLength,h.FangLength,h.TongueLength,h.ForkWidth]);
            _teeth.SetValueNoSignal(h.ToothPairs);_fangs.SetPressedNoSignal(h.Fangs);_tongue.SetPressedNoSignal(h.Tongue);
            _scale.Select((int)s.ScaleShape);_pattern.Select((int)s.Pattern);
            _skinValues.Set([s.ScaleSize,s.ScaleDepth,s.ScaleOverlap,s.Roughness,s.Emission]);
            _belly.SetPressedNoSignal(s.BellyPlates);_primary.Color=C(s.Primary);_secondary.Color=C(s.Secondary);_bellyColour.Color=C(s.Belly);
            _horns.SetPressedNoSignal(e.Horns);_spikeToggle.SetPressedNoSignal(e.Spikes);_crest.SetPressedNoSignal(e.Crest);
            _fins.SetPressedNoSignal(e.Fins);_rattle.SetPressedNoSignal(e.Rattle);_hood.SetPressedNoSignal(e.Hood);
            _spikes.SetValueNoSignal(e.SpikeCount);_extraValues.Set([e.Size]);_noise.Set(p.Noise);
            _useSharedMaterials.SetPressedNoSignal(p.MaterialOverrides is not null);
            _sharedMaterials.Root.Visible=p.MaterialOverrides is not null;
            _sharedMaterials.Set(p.MaterialOverrides??CreatureMaterialSettings.Clay);
        }
        finally{_editing=false;}
        Refresh();
    }

    private void Refresh()
    {
        if(!Active||_editing)return;
        try{_status.Text=_apply(Read());RefreshPose();}
        catch(Exception ex){_status.Text=ex.Message;GD.PushWarning(ex.ToString());}
    }

    private void RefreshPose()
    {
        if(!Active||_editing)return;
        try{var v=_poseValues.Values;_pose((SerpentineMotion)_motion.GetSelectedId(),_elapsed,v[1],v[2],v[3]);}
        catch(Exception ex){_status.Text=ex.Message;GD.PushWarning(ex.ToString());}
    }

    private static CheckBox Toggle(VBoxContainer root,string title,bool enabled)
    {var box=new CheckBox{Text=title,ButtonPressed=enabled};root.AddChild(box);return box;}
    private static ColorPickerButton Colour(VBoxContainer root,string title)
    {root.AddChild(GameControls.Text(title,14));var colour=new ColorPickerButton{EditAlpha=false};root.AddChild(colour);return colour;}
    private static N V(Color c)=>new(c.R,c.G,c.B);
    private static Color C(N v)=>new(v.X,v.Y,v.Z);
}
