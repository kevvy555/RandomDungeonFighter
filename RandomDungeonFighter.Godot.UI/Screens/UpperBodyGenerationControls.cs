using Godot;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;
using RandomDungeonFighter.Godot.UI.Controls;

namespace RandomDungeonFighter.Godot.UI.Screens;

/// <summary>Transient POC controls. Rendering operations are supplied by the
/// host; the UI does not own geometry or native skeleton state.</summary>
public sealed class UpperBodyGenerationControls
{
    public VBoxContainer General {get;}=GameControls.Stack(6);
    public VBoxContainer Torso {get;}=GameControls.Stack(6);
    public VBoxContainer Arms {get;}=GameControls.Stack(6);
    public VBoxContainer Hands {get;}=GameControls.Stack(6);
    public VBoxContainer Pose {get;}=GameControls.Stack(6);
    public VBoxContainer Diagnostics {get;}=GameControls.Stack(6);
    private readonly LowerBodyGenerationControls _lower=new();
    public VBoxContainer Pelvis=>_lower.Pelvis;
    public VBoxContainer Legs=>_lower.Legs;
    public VBoxContainer Feet=>_lower.Feet;
    private readonly Func<UpperBodyParameters,string> _apply;
    private readonly Action<UpperBodyPose> _pose;
    private readonly BodySliderGroup _torso;
    private readonly BodySliderGroup _neck;
    private readonly PairedBodySliders _arms,_hands,_armPose;
    private readonly BodySliderGroup _spine;
    private readonly Label _metrics=GameControls.Text("",14);
    private readonly Label _status=GameControls.Text("",14,GameTheme.Muted);
    private bool _editing;

    public UpperBodyGenerationControls(Func<UpperBodyParameters,string> apply,
        Action<UpperBodyPose> pose,Action<bool> showSkeleton,Action<bool> showBody)
    {
        _apply=apply;_pose=pose;
        var view=new CheckBox{Text="Show full body (off = head close-up)",ButtonPressed=true};
        General.AddChild(view);view.Toggled+=visible=>showBody(visible);
        var skeleton=new CheckBox{Text="Show body skeleton"};
        General.AddChild(skeleton);skeleton.Toggled+=visible=>showSkeleton(visible);
        var morphology=new OptionButton();
        foreach(var preset in Enum.GetValues<UpperBodyMorphPreset>())
            morphology.AddItem(preset.ToString(),(int)preset);
        General.AddChild(GameControls.Text("Body preset",16));
        General.AddChild(morphology);
        morphology.ItemSelected+=_=>
        {
            var preset=(UpperBodyMorphPreset)morphology.GetSelectedId();
            SetMorphology(UpperBodyMorphPresets.Create(preset) with {Lower=LowerBodyMorphPresets.Create(preset)});
        };
        General.AddChild(GameControls.ActionButton("Reset body morphology",()=>{morphology.Select(0);ResetMorphology();}));
        _torso=new BodySliderGroup(Enum.GetValues<TorsoMorph>().Select(m=>new BodySliderSpec(LabelFor(m.ToString()))));
        _neck=new BodySliderGroup(Specs("Neck length","Neck thickness","Neck muscle"));
        Torso.AddChild(GameControls.Text("Torso morphology",19,GameTheme.Gold));Torso.AddChild(_torso.Root);
        Torso.AddChild(GameControls.Text("Neck morphology",19,GameTheme.Gold));Torso.AddChild(_neck.Root);
        Torso.AddChild(GameControls.ActionButton("Reset torso and neck",()=>
        {
            _torso.Set(Neutral(_torso.Count));_neck.Set(Neutral(_neck.Count));RefreshMorph();
        }));
        _arms=new PairedBodySliders(Specs("Upper arm length","Upper arm thickness","Deltoid",
            "Bicep","Tricep","Elbow width","Forearm length","Forearm thickness","Forearm muscle","Wrist width"));
        Arms.AddChild(_arms.Root);Arms.AddChild(GameControls.ActionButton("Reset arms",()=>
        {
            _arms.Set(Neutral(10),Neutral(10));RefreshMorph();
        }));
        _hands=new PairedBodySliders(Specs("Palm length","Palm width","Palm thickness",
            "Finger length","Finger thickness","Thumb size"));
        Hands.AddChild(GameControls.Text("Four fingers and one thumb per hand; rigid digits.",14,GameTheme.Muted));
        Hands.AddChild(_hands.Root);Hands.AddChild(GameControls.ActionButton("Reset hands",()=>
        {
            _hands.Set(Neutral(6),Neutral(6));RefreshMorph();
        }));
        _spine=new BodySliderGroup(new[]{
            Degrees("Spine bend",-30,40),Degrees("Spine twist",-40,40),
            Degrees("Neck turn",-65,65),Degrees("Neck tilt",-35,35)});
        _armPose=new PairedBodySliders(new[]{
            Degrees("Clavicle lift",-15,25),Degrees("Shoulder lift",-25,150),
            Degrees("Shoulder forward",-40,100),Degrees("Shoulder twist",-90,90),
            Degrees("Elbow bend",0,145),Degrees("Forearm twist",-85,85),
            Degrees("Wrist bend",-60,60),Degrees("Wrist side",-25,25)});
        var presets=new OptionButton();
        foreach(var preset in Enum.GetValues<UpperBodyPosePreset>())presets.AddItem(LabelFor(preset.ToString()),(int)preset);
        Pose.AddChild(presets);presets.ItemSelected+=_=>SetPose(UpperBodyPose.Preset((UpperBodyPosePreset)presets.GetSelectedId()));
        Pose.AddChild(GameControls.Text("Spine and neck",19,GameTheme.Gold));Pose.AddChild(_spine.Root);
        Pose.AddChild(GameControls.Text("Arm joints (degrees)",19,GameTheme.Gold));Pose.AddChild(_armPose.Root);
        Pose.AddChild(_lower.Pose);
        AddMotionControls();
        Pose.AddChild(GameControls.ActionButton("Reset pose",()=>{presets.Select(0);SetPose(UpperBodyPose.Neutral);}));
        _torso.Changed+=RefreshMorph;_neck.Changed+=RefreshMorph;_arms.Changed+=RefreshMorph;_hands.Changed+=RefreshMorph;
        _spine.Changed+=RefreshPose;_armPose.Changed+=RefreshPose;
        _lower.MorphChanged+=RefreshMorph;_lower.PoseChanged+=RefreshPose;
        _status.AutowrapMode=TextServer.AutowrapMode.WordSmart;_metrics.AutowrapMode=TextServer.AutowrapMode.WordSmart;
        General.AddChild(_status);Diagnostics.AddChild(_metrics);
        RefreshMorph();showBody(true);
    }

    private static IEnumerable<BodySliderSpec> Specs(params string[] names)=>names.Select(n=>new BodySliderSpec(n));
    private static BodySliderSpec Degrees(string name,float min,float max)=>new(name,min,max,0,.1f);
    private static float[] Neutral(int count)=>Enumerable.Repeat(.5f,count).ToArray();
    private static string LabelFor(string value)=>System.Text.RegularExpressions.Regex.Replace(value,"(?<=[a-z])([A-Z])"," $1");

    private void RefreshMorph()
    {
        if(_editing)return;
        try
        {
            var t=_torso.Values;var n=_neck.Values;
            var values=Enum.GetValues<TorsoMorph>().ToDictionary(m=>m,m=>t[(int)m]);
            _metrics.Text=_apply(new UpperBodyParameters(values,new(n[0],n[1],n[2]),
                Arm(_arms.Left),Arm(_arms.Right),Hand(_hands.Left),Hand(_hands.Right)) {Lower=_lower.Parameters});
            _status.Text="";
        }
        catch(Exception ex){_status.Text=ex.Message;GD.PushWarning(ex.ToString());}
    }

    private void RefreshPose()
    {
        if(_editing)return;
        try
        {
            var s=_spine.Values;
            _pose(new UpperBodyPose(s[0],s[1],s[2],s[3],ArmPose(_armPose.Left),ArmPose(_armPose.Right))
                {LeftLeg=_lower.LeftPose,RightLeg=_lower.RightPose});
            _status.Text="";
        }
        catch(Exception ex){_status.Text=ex.Message;GD.PushWarning(ex.ToString());}
    }

    public void ResetMorphology()=>SetMorphology(UpperBodyParameters.Neutral);

    public void GenerateFromSeed(int seed)=>SetMorphology(UpperBodyMorphPresets.FromSeed(seed) with {Lower=LowerBodyMorphPresets.FromSeed(seed)});

    private void SetMorphology(UpperBodyParameters p)
    {
        _editing=true;
        try
        {
            _torso.Set(Enum.GetValues<TorsoMorph>().Select(m=>p.Torso.GetValueOrDefault(m,.5f)).ToArray());
            _neck.Set([p.Neck.Length,p.Neck.Thickness,p.Neck.Muscle]);
            _arms.Set(ArmValues(p.LeftArm),ArmValues(p.RightArm));
            _hands.Set(HandValues(p.LeftHand),HandValues(p.RightHand));
            _lower.SetMorphology(p.Lower??LowerBodyParameters.Neutral);
        }
        finally{_editing=false;}
        RefreshMorph();
    }

    private static float[] ArmValues(ArmMorphParameters p)=>[p.UpperLength,p.UpperThickness,p.Deltoid,
        p.Bicep,p.Tricep,p.ElbowWidth,p.ForearmLength,p.ForearmThickness,p.ForearmMuscle,p.WristWidth];
    private static float[] HandValues(HandMorphParameters p)=>[p.PalmLength,p.PalmWidth,p.PalmThickness,
        p.FingerLength,p.FingerThickness,p.ThumbSize];

    private void SetPose(UpperBodyPose pose)
    {
        _spine.Set([pose.SpineBend,pose.SpineTwist,pose.NeckTurn,pose.NeckTilt]);
        _armPose.Set(PoseValues(pose.Left),PoseValues(pose.Right));
        _lower.SetPose(pose);
        RefreshPose();
    }

    private void AddMotionControls()
    {
        var modes=new OptionButton();
        foreach(var m in Enum.GetValues<LowerBodyMotion>())modes.AddItem(m.ToString(),(int)m);
        var play=new CheckBox{Text="Play preview motion"};
        var timer=new global::Godot.Timer{WaitTime=1.0/15,Autostart=false};
        Pose.AddChild(GameControls.Text("Lower-body movement demo",19,GameTheme.Gold));
        Pose.AddChild(modes);Pose.AddChild(play);Pose.AddChild(timer);
        float elapsed=0;
        void Sample()=>SetPose(LowerBodyPoses.Sample((LowerBodyMotion)modes.GetSelectedId(),elapsed));
        modes.ItemSelected+=_=>{elapsed=0;Sample();};
        play.Toggled+=on=>{if(on){elapsed=0;timer.Start();}else timer.Stop();};
        timer.Timeout+=()=>{if(Pose.IsVisibleInTree()){elapsed+=(float)timer.WaitTime;Sample();}};
    }

    private static ArmMorphParameters Arm(float[] v)=>new(v[0],v[1],v[2],v[3],v[4],v[5],v[6],v[7],v[8],v[9]);
    private static HandMorphParameters Hand(float[] v)=>new(v[0],v[1],v[2],v[3],v[4],v[5]);
    private static ArmPoseParameters ArmPose(float[] v)=>new(v[0],v[1],v[2],v[3],v[4],v[5],v[6],v[7]);
    private static float[] PoseValues(ArmPoseParameters p)=>[p.ClavicleLift,p.ShoulderLift,p.ShoulderForward,
        p.ShoulderTwist,p.ElbowBend,p.ForearmTwist,p.WristBend,p.WristSide];
}
