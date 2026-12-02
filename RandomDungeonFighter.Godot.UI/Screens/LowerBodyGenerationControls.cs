using Godot;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;
using RandomDungeonFighter.Godot.UI.Controls;

namespace RandomDungeonFighter.Godot.UI.Screens;

/// <summary>Presentation-only controls using the same paired slider contract
/// as arms and hands; independent morph and pose values are not game state.</summary>
internal sealed class LowerBodyGenerationControls
{
    public VBoxContainer Pelvis {get;}=GameControls.Stack(6);
    public VBoxContainer Legs {get;}=GameControls.Stack(6);
    public VBoxContainer Feet {get;}=GameControls.Stack(6);
    public VBoxContainer Pose {get;}=GameControls.Stack(6);
    private readonly BodySliderGroup _pelvis;
    private readonly PairedBodySliders _legs,_feet,_pose;
    public event Action? MorphChanged;
    public event Action? PoseChanged;

    public LowerBodyGenerationControls()
    {
        _pelvis=new(Specs("Pelvis width","Pelvis depth","Hip width","Buttock size","Buttock definition","Waist taper","Leg spacing"));
        _legs=new(Specs("Upper-leg length","Lower-leg length","Thigh thickness","Thigh muscularity","Knee size",
            "Calf thickness","Calf muscularity","Shin definition","Ankle thickness","Leg fat","Leg curvature"));
        _feet=new(Specs("Foot length","Foot width","Foot height","Heel size","Foot arch","Toe length","Toe thickness",
            "Big toe size","Toe spacing","Toe taper"));
        Pelvis.AddChild(GameControls.Text("The torso pelvis-width control sets the waist boundary; these controls shape the attached pelvis.",14,GameTheme.Muted));
        Pelvis.AddChild(_pelvis.Root);Legs.AddChild(_legs.Root);Feet.AddChild(_feet.Root);
        Feet.AddChild(GameControls.Text("Five rigid toes per foot.",14,GameTheme.Muted));
        Pelvis.AddChild(GameControls.ActionButton("Reset pelvis",()=>{_pelvis.Set(Neutral(7));MorphChanged?.Invoke();}));
        Legs.AddChild(GameControls.ActionButton("Reset legs",()=>{_legs.Set(Neutral(11),Neutral(11));MorphChanged?.Invoke();}));
        Feet.AddChild(GameControls.ActionButton("Reset feet",()=>{_feet.Set(Neutral(10),Neutral(10));MorphChanged?.Invoke();}));
        _pose=new(new[]{Degrees("Hip flexion",-45,115),Degrees("Hip abduction",-20,50),Degrees("Hip twist",-45,45),
            Degrees("Knee flexion",0,138),Degrees("Ankle flexion",-40,40),Degrees("Ankle roll",-20,20)});
        Pose.AddChild(GameControls.Text("Leg joints (degrees)",19,GameTheme.Gold));Pose.AddChild(_pose.Root);
        _pelvis.Changed+=()=>MorphChanged?.Invoke();_legs.Changed+=()=>MorphChanged?.Invoke();_feet.Changed+=()=>MorphChanged?.Invoke();
        _pose.Changed+=()=>PoseChanged?.Invoke();
    }

    public LowerBodyParameters Parameters
    {
        get
        {
            var p=_pelvis.Values;
            return new(new(p[0],p[1],p[2],p[3],p[4],p[5],p[6]),
                Leg(_legs.Left),Leg(_legs.Right),Foot(_feet.Left),Foot(_feet.Right));
        }
    }
    public LegPoseParameters LeftPose=>LegPose(_pose.Left);
    public LegPoseParameters RightPose=>LegPose(_pose.Right);
    public void SetMorphology(LowerBodyParameters p)
    {
        var v=p.Pelvis;
        _pelvis.Set([v.Width,v.Depth,v.HipWidth,v.ButtockSize,v.ButtockDefinition,v.WaistTaper,v.LegSpacing]);
        _legs.Set(LegValues(p.LeftLeg),LegValues(p.RightLeg));
        _feet.Set(FootValues(p.LeftFoot),FootValues(p.RightFoot));
    }
    public void SetPose(UpperBodyPose p)=>_pose.Set(PoseValues(p.LeftLeg),PoseValues(p.RightLeg));
    private static IEnumerable<BodySliderSpec> Specs(params string[] names)=>names.Select(n=>new BodySliderSpec(n));
    private static BodySliderSpec Degrees(string name,float min,float max)=>new(name,min,max,0,.1f);
    private static float[] Neutral(int count)=>Enumerable.Repeat(.5f,count).ToArray();
    private static LegMorphParameters Leg(float[] a)=>new(a[0],a[1],a[2],a[3],a[4],a[5],a[6],a[7],a[8],a[9],a[10]);
    private static FootMorphParameters Foot(float[] a)=>new(a[0],a[1],a[2],a[3],a[4],a[5],a[6],a[7],a[8],a[9]);
    private static LegPoseParameters LegPose(float[] a)=>new(a[0],a[1],a[2],a[3],a[4],a[5]);
    private static float[] LegValues(LegMorphParameters p)=>[p.UpperLength,p.LowerLength,p.ThighThickness,p.ThighMuscularity,
        p.KneeSize,p.CalfThickness,p.CalfMuscularity,p.ShinDefinition,p.AnkleThickness,p.Fat,p.Curvature];
    private static float[] FootValues(FootMorphParameters p)=>[p.Length,p.Width,p.Height,p.HeelSize,p.Arch,p.ToeLength,
        p.ToeThickness,p.BigToeSize,p.ToeSpacing,p.ToeTaper];
    private static float[] PoseValues(LegPoseParameters p)=>[p.HipFlexion,p.HipAbduction,p.HipTwist,p.KneeFlexion,p.AnkleFlexion,p.AnkleRoll];
}
