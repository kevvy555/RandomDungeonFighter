using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Animation;

public sealed record PhysicalRigJoint(RigPart Layout, JointPoseMapping Local, bool Visible,
    Matrix4x4 MeshTransform)
{
    public Matrix4x4 JointTransform {get;init;}
}

/// <summary>Sampled rig shared by contact geometry and rendering. Mesh transforms
/// are in unscaled upright rig units, relative to the creature's occupied center.</summary>
public sealed class PhysicalRigSnapshot
{
    public CreatureRigLayout Layout {get;}
    public IReadOnlyList<PhysicalRigJoint> Joints {get;}
    public Vector3 CenterOffset {get;}
    public bool IsDead {get;}
    public float Scale {get;}
    public float StandingHalfHeight {get;}
    public bool UsesAnatomicalScale {get;}
    public int? KickSide {get;}
    public float BobScale {get;}

    private PhysicalRigSnapshot(CreatureRigLayout layout,IReadOnlyList<PhysicalRigJoint> joints,
        Vector3 center,bool dead,float scale,int? kickSide,float bobScale,float standingHalfHeight,bool anatomical)
    { Layout=layout;Joints=joints;CenterOffset=center;IsDead=dead;Scale=scale;KickSide=dead?null:kickSide;BobScale=bobScale;
        StandingHalfHeight=standingHalfHeight;UsesAnatomicalScale=anatomical; }

    public static PhysicalRigSnapshot Create(CreatureEntity creature,CreatureRigLayout layout,
        SpeciesDefinition? species,AnimationPose? pose,GroundContactInfo? groundContact=null,int? kickSide=null,float bobScale=1,NativeCreaturePose? nativePose=null,Vector3? resolvedCenter=null,PhysicalAnatomyCalibration? calibration=null)
    {
        var dead=creature.IsDead;
        // The explicit scale applies to both standing and lying posture.
        // Legacy callers retain their existing radius-fit contract.
        var anatomical=calibration is not null;
        var radius=creature.CollisionRadius>0?Math.Clamp(creature.CollisionRadius,.01f,.49f):.35f;
        var scale=anatomical?calibration!.TilesPerMetre:layout.LargestExtent>0?2*radius/layout.LargestExtent:1;
        var halfHeight=anatomical?calibration!.Envelope(layout).HalfHeight:radius;
        var supportExtent=anatomical?(dead?layout.BoundsSize.Z:2*halfHeight/scale):layout.LargestExtent;
        var constraints=ResolveConstraints(species);
        var nativeLimits=NativeJointLimits.Overrides(species);
        var torso=layout.Parts.FirstOrDefault(p=>p.Part.PartType==BodyPartType.Torso)?.Size.X??1;
        var rootRotation=dead?Matrix4x4.CreateRotationX(MathF.PI/2):Matrix4x4.Identity;
        // Preserve the shared contact/visual envelope. Bob is vertical scaling
        // in upright rig coordinates, with planted-foot alignment applied below.
        bobScale=dead||nativePose is not null?1:Math.Clamp(bobScale,.01f,2f);
        var rootTransform=rootRotation*Matrix4x4.CreateScale(1,bobScale,1);
        var center=-Vector3.Transform(layout.BoundsCenter,rootTransform);
        if(!dead&&nativePose is not null&&float.IsFinite(nativePose.RootTranslation.LengthSquared()))
            center+=Vector3.Clamp(nativePose.RootTranslation,new Vector3(-layout.LargestExtent*.1f),new Vector3(layout.LargestExtent*.1f));
        if(!dead&&nativePose is not null&&resolvedCenter is { } fixedCenter&&float.IsFinite(fixedCenter.LengthSquared()))center=fixedCenter;
        var joints=new List<PhysicalRigJoint>(layout.Parts.Count);
        var parents=new Dictionary<EntityId,(Matrix4x4 Matrix,bool Visible)>();
        foreach(var p in layout.Parts)
        {
            var sample=!dead&&pose is not null&&pose.TryGetPartPose(p.Part.PartType,p.PoseIndex,out var value)
                ?value:default;
            constraints.TryGetValue(p.Part.PartType,out var constraint);
            var mapped=!dead&&nativePose is not null&&nativePose.TryGet(p.Part.PartType,p.PoseIndex,out var angles)
                ?(nativeLimits.GetValueOrDefault(p.Part.PartType)??NativeJointLimits.For(p.Part.PartType)).Resolve(p.Part.PartType,p.PoseIndex,angles)
                :JointPoseMapping.Resolve(sample,constraint,torso);
            if(dead)mapped=mapped with {Rotation=Vector3.Zero};
            var parent=p.ParentId is { } id?parents[id]:(Matrix4x4.Identity,
                AnatomicalHierarchy.GetParentType(p.Part.PartType) is null);
            var visible=parent.Item2&&!p.Part.IsSevered;
            // Node3D default Euler order is YXZ; row-vector composition is Z,X,Y.
            var r=mapped.Rotation;
            var local=Matrix4x4.CreateRotationZ(r.Z)*Matrix4x4.CreateRotationX(r.X)*
                Matrix4x4.CreateRotationY(r.Y)*Matrix4x4.CreateTranslation(p.Pivot+mapped.Translation);
            var matrix=local*parent.Item1;
            parents.Add(p.Part.ComponentId,(matrix,visible));
            var mesh=Matrix4x4.CreateScale(p.Size)*Matrix4x4.CreateTranslation(p.MeshCenter)*
                matrix*rootTransform*Matrix4x4.CreateTranslation(center);
            joints.Add(new(p,mapped,visible,mesh){JointTransform=matrix*rootTransform*Matrix4x4.CreateTranslation(center)});
        }
        if(dead||resolvedCenter is null&&groundContact is not null&&!groundContact.IsAirborne)
        {
            var bottoms=new List<float>();
            foreach(var j in joints.Where(j=>j.Visible&&(dead||j.Layout.Part.PartType==BodyPartType.Foot&&
                groundContact!.GetLegState(j.Layout.PoseIndex)==LegPlantState.Planted)))
                for(var x=-1;x<=1;x+=2)
                for(var y=-1;y<=1;y+=2)
                for(var z=-1;z<=1;z+=2)
                    bottoms.Add(Vector3.Transform(new Vector3(x,y,z)*.5f,j.MeshTransform).Y);
            var offset=Vector3.UnitY*FootContactAlignment.Offset(bottoms,supportExtent);
            center+=offset;
            for(var i=0;i<joints.Count;i++)joints[i]=joints[i] with
                {MeshTransform=joints[i].MeshTransform*Matrix4x4.CreateTranslation(offset),
                    JointTransform=joints[i].JointTransform*Matrix4x4.CreateTranslation(offset)};
        }
        return new(layout,joints,center,dead,scale,kickSide,bobScale,halfHeight,anatomical);
    }

    /// <summary>Camera anchor in unscaled rig metres, from the visible eyes'
    /// forward surfaces. Eyeless species use the forward head surface;
    /// missing heads fall back to the occupied center. No new gameplay state.</summary>
    public Vector3 EyeAnchor()
    {
        if(IsDead)return Vector3.Zero;
        var eyes=Joints.Where(j=>j.Visible&&j.Layout.Part.PartType==BodyPartType.Eye).ToArray();
        var anchors=eyes.Length>0?eyes:Joints.Where(j=>j.Visible&&j.Layout.Part.PartType==BodyPartType.Head).ToArray();
        if(anchors.Length==0)return Vector3.Zero;
        var sum=Vector3.Zero;
        foreach(var joint in anchors)
            sum+=Vector3.Transform(new Vector3(0,0,.5f),joint.MeshTransform);
        return sum/anchors.Length;
    }

    public static bool IsRounded(BodyPartType type)=>type is BodyPartType.Head or BodyPartType.Eye or BodyPartType.Shoulder;

    private static IReadOnlyDictionary<BodyPartType,JointConstraint> ResolveConstraints(SpeciesDefinition? species)
    {
        var result=new Dictionary<BodyPartType,JointConstraint>(JointConstraint.HumanoidDefaults);
        if(species is not null)Add(species.BodyPartSlots);
        return result;
        void Add(IEnumerable<BodyPartSlotTemplate> slots)
        {
            foreach(var slot in slots)
            {
                if(slot.JointConstraint is { } constraint)result[slot.PartType]=constraint;
                if(slot.SubParts is { } children)Add(children);
            }
        }
    }
}
