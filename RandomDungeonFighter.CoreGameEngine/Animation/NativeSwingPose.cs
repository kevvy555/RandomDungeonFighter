using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Animation.Clips;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Animation;

/// <summary>Physical action poses driven exclusively by the accepted swing
/// timeline. Legacy planar clips remain available to legacy hosts.
/// All joints rotate about their fixed attachment; never translate a limb.</summary>
public static class NativeSwingPose
{
    public static float StrikeStart(float impactFraction)=>Math.Max(.01f,impactFraction-.20f);

    public static void Apply(NativeCreaturePose pose,IReadOnlyList<RigPart> parts,
        EquippedGripAssessment grip,float progress,Vector3? localAim=null,float? impactFraction=null)
    {
        if(!float.IsFinite(progress))return;
        progress=Math.Clamp(progress,0,1);
        var impact=impactFraction is { } f&&float.IsFinite(f)&&f>0&&f<=1?f:SwingClipFactory.Timing(grip.Style).ImpactFraction;
        var windup=StrikeStart(impact);
        var follow=impact+(1-impact)*.4f;
        var weight=progress<=windup?Smooth(progress/windup):progress>=follow
            ?1-Smooth((progress-follow)/Math.Max(.0001f,1-follow)):1;
        if(weight<=0)return;
        var aim=localAim is { } a&&float.IsFinite(a.LengthSquared())&&a.LengthSquared()>.00001f
            ?Vector3.Normalize(a):Vector3.UnitZ;
        var pitch=MathF.Asin(Math.Clamp(aim.Y,-1,1));
        var yaw=MathF.Atan2(aim.X,aim.Z);
        var heavy=grip.Style is GripStyle.OneHandHeavy or GripStyle.TwoHandHeavy;
        var twoHand=grip.Style is GripStyle.TwoHandLight or GripStyle.TwoHandHeavy;
        var hands=grip.ParticipatingHandIds.ToHashSet();
        var byId=parts.ToDictionary(p=>p.Part.ComponentId);
        foreach(var hand in parts.Where(p=>p.Part.PartType==BodyPartType.Hand&&hands.Contains(p.Part.ComponentId)&&!p.Part.IsSevered))
        {
            if(hand.ParentId is not { } lowerId||!byId.TryGetValue(lowerId,out var lower)||
                lower.Part.PartType!=BodyPartType.LowerArm||lower.Part.IsSevered||
                lower.ParentId is not { } upperId||!byId.TryGetValue(upperId,out var upper)||
                upper.Part.PartType!=BodyPartType.UpperArm||upper.Part.IsSevered)continue;
            var side=upper.PoseIndex%2==0?1f:-1f;
            // Overhead wind-up, extend toward aim at the impact phase,
            // follow through downward and blend back into the current gait.
            var shoulder=Sample(progress,windup,impact,follow,heavy?2.65f:2.2f,1.22f+pitch,.55f+pitch*.5f);
            var elbow=Sample(progress,windup,impact,follow,heavy?1.3f:.92f,.14f,.44f);
            var abduction=twoHand?-.12f:.18f;
            var wrist=Sample(progress,windup,impact,follow,-.3f,.15f,.38f);
            Blend(pose,upper,new(shoulder,abduction,Math.Clamp(yaw*side,-1.25f,1.25f)),weight);
            Blend(pose,lower,new(elbow),weight);
            Blend(pose,hand,new(wrist,0,.10f),weight);
            foreach(var finger in parts.Where(p=>p.ParentId==hand.Part.ComponentId&&p.Part.PartType==BodyPartType.Finger))
                Blend(pose,finger,new(.8f),weight);
        }
    }

    private static void Blend(NativeCreaturePose pose,RigPart part,NativeJointAngles target,float weight)
    {
        pose.TryGet(part.Part.PartType,part.PoseIndex,out var prior);
        pose.Set(part.Part.PartType,part.PoseIndex,NativeJointAngles.Blend(prior,target,weight));
    }

    private static float Sample(float p,float windup,float impact,float follow,float raised,float strike,float finish)
    {
        if(p<=windup)return raised;
        if(p<=impact)return Lerp(raised,strike,Smooth((p-windup)/Math.Max(.0001f,impact-windup)));
        if(p<=follow)return Lerp(strike,finish,Smooth((p-impact)/Math.Max(.0001f,follow-impact)));
        return finish;
    }

    private static float Smooth(float t){t=Math.Clamp(t,0,1);return t*t*(3-2*t);}
    private static float Lerp(float a,float b,float t)=>a+(b-a)*t;
}
