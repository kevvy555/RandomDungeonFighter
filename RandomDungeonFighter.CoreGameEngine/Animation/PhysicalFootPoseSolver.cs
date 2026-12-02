using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Animation;

/// <summary>Bounded visual pelvis adjustment on the authoritative occupied center.
/// Trial contact caches and poses are independent; only the chosen solution
/// is committed. No motion or collision authority is transferred to animation.</summary>
public static class PhysicalFootPoseSolver
{
    public sealed record Result(PhysicalRigSnapshot Snapshot,NativeCreaturePose Pose,TerrainFootPlacement Feet);

    public static Result Solve(WorldVolumeQueries world,SpatialCoordinate position,PhysicalRigFrame frame,
        CreatureEntity creature,SpeciesDefinition? species,AnimationPose? legacy,PhysicalRigSnapshot initial,
        NativeCreaturePose native,GroundContactInfo ground,TerrainFootPlacement feet,PhysicalAnatomyCalibration? calibration)
    {
        var ordinaryPose=native.Copy();
        var ordinaryFeet=feet.Copy();
        var ordinary=ordinaryFeet.Apply(world,position,frame,initial,ordinaryPose,ground,species);
        PhysicalRigSnapshot Sample(NativeCreaturePose pose,Vector3 center)
            =>PhysicalRigSnapshot.Create(creature,initial.Layout,species,legacy,ground,initial.KickSide,
                nativePose:pose,resolvedCenter:center,calibration:calibration);
        var best=new Result(ordinary?Sample(ordinaryPose,initial.CenterOffset):initial,ordinaryPose,ordinaryFeet);
        // Legacy fit is unchanged. Only candidate anatomical scale uses the
        // bounded pelvis correction; never shift a falling or kicking body.
        if(calibration is null||ground.IsAirborne||initial.IsDead)return best;
        var desired=initial.Joints.Count(j=>j.Visible&&
            j.Layout.Part.PartType==RandomDungeonFighter.CoreGameEngine.Physical.Components.BodyPartType.Foot&&
            ground.GetLegState(j.Layout.PoseIndex)==LegPlantState.Planted);
        if(best.Feet.LockedFeet>=desired)return best;
        var limit=Math.Min(initial.Layout.BoundsSize.Y*.08f,.12f);
        if(limit<=0)return best;
        foreach(var fraction in new[]{.25f,.5f,.75f,1f})
        foreach(var sign in new[]{-1f,1f})
        {
            var center=initial.CenterOffset+Vector3.UnitY*(limit*fraction*sign);
            var trialPose=native.Copy();var trialFeet=feet.Copy();
            var start=Sample(trialPose,center);
            if(!trialFeet.Apply(world,position,frame,start,trialPose,ground,species)||
               trialFeet.LockedFeet<=best.Feet.LockedFeet)continue;
            var resolved=Sample(trialPose,center);
            if(!FitsTerrain(world,position,frame,resolved))continue;
            best=new(resolved,trialPose,trialFeet);
            if(best.Feet.LockedFeet>=desired)return best;
        }
        return best;
    }

    /// <summary>Conservative per-part terrain clearance of a trial pose.
    /// Tiny tolerance allows actual contact at a voxel support face.</summary>
    public static bool FitsTerrain(WorldVolumeQueries world,SpatialCoordinate position,PhysicalRigFrame frame,
        PhysicalRigSnapshot snapshot)
    {
        foreach(var joint in snapshot.Joints.Where(j=>j.Visible))
        {
            var min=new Vector3(float.PositiveInfinity);var max=new Vector3(float.NegativeInfinity);
            for(var x=-1;x<=1;x+=2)
            for(var y=-1;y<=1;y+=2)
            for(var z=-1;z<=1;z+=2)
            {
                var corner=frame.ToWorld(Vector3.Transform(new Vector3(x,y,z)*.5f,joint.MeshTransform))*snapshot.Scale;
                min=Vector3.Min(min,corner);max=Vector3.Max(max,corner);
            }
            var center=(min+max)*.5f;
            var extent=Vector3.Max(max-min-new Vector3(.0002f),new Vector3(.00001f));
            var minimum=SpatialCoordinateMath.Translate(position,world.SegmentSize,
                center.X-extent.X*.5f,center.Y-extent.Y*.5f,center.Z-extent.Z*.5f);
            if(!world.HasClearance(minimum,extent.X,extent.Y,extent.Z))return false;
        }
        return true;
    }
}
