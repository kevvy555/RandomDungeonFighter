using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Animation;

/// <summary>Session-owned foot locks. Raycast against actual voxel terrain,
/// solve in the hip parent frame, retain the canonical collision anchor.
/// Unreachable or unsupported locks are released; no physical body movement.</summary>
public sealed class TerrainFootPlacement
{
    private readonly Dictionary<EntityId,SpatialCoordinate> _locked=new();
    private readonly HashSet<EntityId> _releasedUntilSwing=new();
    private SpatialCoordinate? _previous;
    private Vector3 _up;
    public int LockedFeet=>_locked.Count;

    /// <summary>Stage a trial against an independent contact cache. A failed
    /// pelvis displacement must not release an already planted foot.</summary>
    public TerrainFootPlacement Copy()
    {
        var result=new TerrainFootPlacement{_previous=_previous,_up=_up};
        foreach(var (id,target) in _locked)result._locked.Add(id,target);
        result._releasedUntilSwing.UnionWith(_releasedUntilSwing);
        return result;
    }
    public bool TryGetLockedTarget(EntityId foot,out SpatialCoordinate target)=>_locked.TryGetValue(foot,out target);
    public void Clear(){_locked.Clear();_releasedUntilSwing.Clear();_previous=null;}

    public bool Apply(WorldVolumeQueries world,SpatialCoordinate center,PhysicalRigFrame frame,
        PhysicalRigSnapshot snapshot,NativeCreaturePose pose,GroundContactInfo contact,SpeciesDefinition? species)
    {
        if(snapshot.IsDead||contact.IsAirborne||!center.IsValid||snapshot.BobScale!=1||snapshot.Scale<=0)
        {Clear();return false;}
        var size=world.SegmentSize;
        if(_previous is { } old&&(old.Segment!=center.Segment||
            PhysicalSight.Difference(center,old,size).LengthSquared()>1||Vector3.Dot(_up,frame.Up)<.95f))
            Clear();
        _previous=center;_up=frame.Up;
        var byId=snapshot.Joints.ToDictionary(j=>j.Layout.Part.ComponentId);
        var limits=NativeJointLimits.Overrides(species);
        var active=new HashSet<EntityId>();
        var changed=false;
        foreach(var foot in snapshot.Joints.Where(j=>j.Visible&&j.Layout.Part.PartType==BodyPartType.Foot))
        {
            var id=foot.Layout.Part.ComponentId;
            if(contact.GetLegState(foot.Layout.PoseIndex)!=LegPlantState.Planted||
               foot.Layout.ParentId is not { } shinId||!byId.TryGetValue(shinId,out var shin)||!shin.Visible||
               shin.Layout.ParentId is not { } hipId||!byId.TryGetValue(hipId,out var hip)||!hip.Visible||
               shin.Layout.Part.PartType!=BodyPartType.LowerLeg||hip.Layout.Part.PartType!=BodyPartType.UpperLeg)
                continue;
            active.Add(id);
            var nominal=frame.Point(center,size,Vector3.Transform(new Vector3(0,-.5f,0),foot.MeshTransform),snapshot.Scale);
            if(_releasedUntilSwing.Contains(id))continue;
            if(_locked.TryGetValue(id,out var target))
            {
                if(StillSupported(world,target,frame.Up)&&
                    PhysicalSight.Difference(target,nominal,size).LengthSquared()<.25f&&
                    TrySolve(foot,shin,hip,byId,frame,center,target,size,snapshot.Scale,pose,limits))
                {changed=true;continue;}
                // A lost stance target is released, never silently slid to a
                // new terrain point in the same planted phase.
                _locked.Remove(id);_releasedUntilSwing.Add(id);continue;
            }
            if(Probe(world,center,nominal,frame.Up,out target)&&
                TrySolve(foot,shin,hip,byId,frame,center,target,size,snapshot.Scale,pose,limits))
            {_locked[id]=target;changed=true;}
        }
        foreach(var id in _locked.Keys.Where(id=>!active.Contains(id)).ToArray())_locked.Remove(id);
        _releasedUntilSwing.RemoveWhere(id=>!active.Contains(id));
        return changed;
    }

    private static bool Probe(WorldVolumeQueries world,SpatialCoordinate center,SpatialCoordinate nominal,
        Vector3 up,out SpatialCoordinate point)
    {
        point=SpatialCoordinate.None;
        // Start at the foot's tangent projection on the actor's centre plane.
        // This avoids a ray starting inside a stair or neighboring higher cell.
        var d=PhysicalSight.Difference(nominal,center,world.SegmentSize);
        d-=up*Vector3.Dot(d,up);
        var origin=Shift(center,d,world.SegmentSize);
        if(world.IsSolid(origin))return false;
        var reach=Math.Clamp(Math.Abs(Vector3.Dot(PhysicalSight.Difference(nominal,center,world.SegmentSize),up))+.22f,.05f,.8f);
        var hit=VoxelRaycast.FirstSolid(world,origin,-up,reach);
        if(hit is not { } h||h.Distance<.0001)return false;
        point=Shift(origin,-up*(float)Math.Max(0,h.Distance-.0003),world.SegmentSize);
        return true;
    }

    private static bool StillSupported(WorldVolumeQueries world,SpatialCoordinate target,Vector3 up)
        =>!world.IsSolid(target)&&world.IsSolid(Shift(target,-up*.002f,world.SegmentSize));

    private static bool TrySolve(PhysicalRigJoint foot,PhysicalRigJoint shin,PhysicalRigJoint hip,
        IReadOnlyDictionary<EntityId,PhysicalRigJoint> byId,PhysicalRigFrame frame,SpatialCoordinate center,
        SpatialCoordinate target,int size,float scale,NativeCreaturePose pose,
        IReadOnlyDictionary<BodyPartType,NativeJointLimits> limits)
    {
        if(hip.Layout.ParentId is not { } parentId||!byId.TryGetValue(parentId,out var parent))return false;
        var parentMatrix=parent.JointTransform;
        if(!Matrix4x4.Invert(parentMatrix,out var inverse))return false;
        var sole=frame.ToRig(PhysicalSight.Difference(target,center,size))/scale;
        var ankle=sole-foot.Layout.MeshCenter+Vector3.UnitY*(foot.Layout.Size.Y*.5f);
        var local=Vector3.Transform(ankle,inverse)-hip.Layout.Pivot;
        var side=hip.Layout.PoseIndex;
        NativeJointLimits Limit(BodyPartType type)=>limits.GetValueOrDefault(type)??NativeJointLimits.For(type);
        if(!NativeLimbIk.TrySolve(local,Vector3.UnitZ,shin.Layout.Pivot.Length(),foot.Layout.Pivot.Length(),
            BodyPartType.UpperLeg,side,Limit(BodyPartType.UpperLeg),Limit(BodyPartType.LowerLeg),out var upper,out var lower))
            return false;
        var hipRotation=NativeLimbIk.Rotation(Limit(BodyPartType.UpperLeg).Resolve(BodyPartType.UpperLeg,side,upper).Rotation);
        var shinRotation=NativeLimbIk.Rotation(Limit(BodyPartType.LowerLeg).Resolve(BodyPartType.LowerLeg,shin.Layout.PoseIndex,lower).Rotation);
        parentMatrix.Translation=Vector3.Zero;
        var ankleRotation=shinRotation*hipRotation*parentMatrix;
        var footAngles=NativeLimbIk.Angles(BodyPartType.Foot,foot.Layout.PoseIndex,Matrix4x4.Transpose(ankleRotation));
        var footRotation=NativeLimbIk.Rotation(Limit(BodyPartType.Foot).Resolve(BodyPartType.Foot,foot.Layout.PoseIndex,footAngles).Rotation)*ankleRotation;
        var offset=foot.Layout.MeshCenter-Vector3.UnitY*foot.Layout.Size.Y*.5f;
        if(Vector3.Distance(Vector3.TransformNormal(offset,footRotation),offset)>.002f)return false;
        pose.Set(BodyPartType.UpperLeg,side,upper);
        pose.Set(BodyPartType.LowerLeg,shin.Layout.PoseIndex,lower);
        pose.Set(BodyPartType.Foot,foot.Layout.PoseIndex,footAngles);
        return true;
    }

    private static SpatialCoordinate Shift(SpatialCoordinate p,Vector3 d,int size)
        =>SpatialCoordinateMath.Translate(p,size,d.X,d.Y,d.Z);
}
