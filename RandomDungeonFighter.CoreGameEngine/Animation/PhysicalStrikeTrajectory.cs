using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Animation;

/// <summary>Reconstruct the active strike phase using the same native joint
/// sampler as the visible impact. No clock advancement, root movement or
/// second gameplay event. The actor and target anchors are held at impact.
/// This bounded sample is not continuous collision detection.</summary>
public static class PhysicalStrikeTrajectory
{
    public const int Intervals=12;

    public static IEnumerable<PhysicalRigSnapshot> Sample(CreatureEntity creature,
        SpeciesDefinition? species,AnimationPose? legacy,NativeCreaturePose impactPose,
        PhysicalRigSnapshot impact,GroundContactInfo ground,EquippedGripAssessment grip,
        ItemInstance weapon,Vector3? localAim,float impactFraction,PhysicalAnatomyCalibration calibration)
    {
        if(!float.IsFinite(impactFraction)||impactFraction<=0||impactFraction>1||
            impact.IsDead||!impact.UsesAnatomicalScale)yield break;
        var start=NativeSwingPose.StrikeStart(impactFraction);
        for(var i=0;i<Intervals;i++)
        {
            var phase=start+(impactFraction-start)*i/Intervals;
            // Native strike weight is one throughout this interval. Copy the
            // resolved impact stance, then replace the same participating arm
            // tracks and resolve the actual secondary grip again.
            var pose=impactPose.Copy();
            NativeSwingPose.Apply(pose,impact.Layout.Parts,grip,phase,localAim,impactFraction);
            var snapshot=PhysicalRigSnapshot.Create(creature,impact.Layout,species,legacy,ground,
                impact.KickSide,nativePose:pose,resolvedCenter:impact.CenterOffset,calibration:calibration);
            if(NativeSupportGrip.Apply(snapshot,pose,grip,weapon,species))
                snapshot=PhysicalRigSnapshot.Create(creature,impact.Layout,species,legacy,ground,
                    impact.KickSide,nativePose:pose,resolvedCenter:impact.CenterOffset,calibration:calibration);
            yield return snapshot;
        }
        yield return impact;
    }
}
