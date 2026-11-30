using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Combat;

public readonly record struct PhysicalMeleeCandidate(CreatureEntity Creature,SpatialCoordinate Position,
    float Facing,PhysicalRigSnapshot Rig);
public readonly record struct PhysicalMeleeContact(CreatureEntity Creature,BodyPartComponent Part,
    SpatialCoordinate Position,float Distance);

/// <summary>Ray contacts the nearest visible anatomical primitive, using the same
/// pose, hierarchy, scale and shape as the renderer. No terrain or door can be hit through.</summary>
public static class PhysicalMeleeTargeting
{
    public static PhysicalMeleeContact? FirstContact(WorldVolumeQueries world,CelestialBodyState body,
        SpatialCoordinate origin,Vector3 direction,float reach,IEnumerable<PhysicalMeleeCandidate> candidates)
    {
        var length=direction.Length();
        if(!float.IsFinite(length)||length<.00001f||!float.IsFinite(reach)||reach<=0||reach>10000)return null;
        direction/=length;
        PhysicalMeleeContact? best=null;
        var blockingCells=PhysicalCorpseStacks.BlockingCells(body,world.SegmentSize).ToArray();
        foreach(var candidate in candidates.OrderBy(c=>c.Creature.Id.Value))
        {
            if(!candidate.Creature.IsActive||candidate.Rig.IsDead!=candidate.Creature.IsDead||
                !(candidate.Creature.IsTargetable||candidate.Creature.IsCorpseAttackable))continue;
            var relative=PhysicalSight.Difference(origin,candidate.Position,world.SegmentSize);
            if(relative.LengthSquared()>(reach+2)*(reach+2))continue;
            var localOrigin=ToRig(relative,candidate.Facing)/candidate.Rig.Scale;
            var localDirection=ToRig(direction,candidate.Facing)/candidate.Rig.Scale;
            var detached=candidate.Rig.Layout.GetDetachedPartIds();
            foreach(var joint in candidate.Rig.Joints.Where(j=>j.Visible&&!detached.Contains(j.Layout.Part.ComponentId)).OrderBy(j=>j.Layout.Part.ComponentId.Value))
            {
                if(!Matrix4x4.Invert(joint.MeshTransform,out var inverse))continue;
                var o=Vector3.Transform(localOrigin,inverse);
                var d=Vector3.TransformNormal(localDirection,inverse);
                var distance=PhysicalRigSnapshot.IsRounded(joint.Layout.Part.PartType)
                    ?Sphere(o,d):Box(o,d);
                if(distance is not { } t||t>reach||best is { } hit&&t>=hit.Distance)continue;
                var point=SpatialCoordinateMath.Translate(origin,world.SegmentSize,direction.X*t,direction.Y*t,direction.Z*t);
                if(!PhysicalSight.IsClear(world,body.Doors,origin,point)||
                    PhysicalCorpseStacks.BlocksRay(blockingCells,origin,point,world.SegmentSize,
                        candidate.Creature.IsDead?VoxelAddress.FromPosition(candidate.Position,world.SegmentSize):null))continue;
                best=new(candidate.Creature,joint.Layout.Part,point,t);
            }
        }
        return best;
    }

    private static Vector3 ToRig(Vector3 v,float facing)
    {
        var sin=MathF.Sin(facing);var cos=MathF.Cos(facing);
        return new(v.X*cos+v.Y*sin,v.Z,v.X*sin-v.Y*cos);
    }

    private static float? Sphere(Vector3 origin,Vector3 direction)
    {
        var a=direction.LengthSquared();
        var b=Vector3.Dot(origin,direction);
        var c=origin.LengthSquared()-.25f;
        if(c<=0)return 0;
        var discriminant=b*b-a*c;
        if(a<=0||discriminant<0)return null;
        var t=(-b-MathF.Sqrt(discriminant))/a;
        return t>=0?t:null;
    }

    private static float? Box(Vector3 origin,Vector3 direction)
    {
        var enter=0f;var exit=float.PositiveInfinity;
        bool Axis(float o,float d)
        {
            if(Math.Abs(d)<1e-8f)return o>=-.5f&&o<=.5f;
            var a=(-.5f-o)/d;var b=(.5f-o)/d;
            enter=Math.Max(enter,Math.Min(a,b));exit=Math.Min(exit,Math.Max(a,b));
            return enter<=exit;
        }
        return Axis(origin.X,direction.X)&&Axis(origin.Y,direction.Y)&&Axis(origin.Z,direction.Z)?enter:null;
    }
}
