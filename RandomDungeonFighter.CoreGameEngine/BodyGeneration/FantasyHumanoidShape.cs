using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

/// <summary>Opt-in large-scale fantasy proportions. All values are normalized,
/// .5 is neutral. The continuous common rest-space transform keeps every
/// declared seam coincident and moves the rest pivots with the surface.</summary>
public sealed record FantasyHumanoidMorph(float Height=.5f,float Bulk=.5f,float UpperBody=.5f,
    float Hunch=.5f,float ArmLength=.5f,float ForearmMass=.5f,float HandMass=.5f,
    float LegMass=.5f,float FootMass=.5f,float SkullWidth=.5f,float SkullLength=.5f,
    float Brow=.5f,float Jaw=.5f,float Muzzle=.5f,float EarPoint=.5f)
{
    public static FantasyHumanoidMorph Neutral {get;}=new();
    public void Validate()=>LowerBodyMorphRange.Validate(Height,Bulk,UpperBody,Hunch,ArmLength,
        ForearmMass,HandMass,LegMass,FootMass,SkullWidth,SkullLength,Brow,Jaw,Muzzle,EarPoint);
}

public static class FantasyHumanoidShape
{
    public static CreatureGeometry Apply(CreatureGeometry source,FantasyHumanoidMorph settings)
    {
        ArgumentNullException.ThrowIfNull(source);ArgumentNullException.ThrowIfNull(settings);settings.Validate();
        if(settings==FantasyHumanoidMorph.Neutral)return source;
        var bones=source.Skeleton.Bones;
        var transform=new RestShape(settings,bones);
        var skeleton=new IndexedBodySkeleton(bones.Select(b=>b with {Pivot=transform.Point(b.Pivot)}));
        var parts=source.Sections.Select(s=>
        {
            var mesh=new MorphMesh(s.Mesh.Vertices.Select(transform.Point),s.Mesh.Indices,s.Mesh.Uvs);
            return s with {Mesh=mesh,Normals=Array.AsReadOnly(mesh.Normals(mesh.Vertices))};
        }).ToArray();
        return new(skeleton,parts,source.Seams);
    }

    private sealed class RestShape
    {
        private readonly FantasyHumanoidMorph _p;
        private readonly IReadOnlyList<IndexedBodyBone> _bones;
        internal RestShape(FantasyHumanoidMorph p,IReadOnlyList<IndexedBodyBone> bones){_p=p;_bones=bones;}
        private Vector3 Bone(BodyBoneId id)=>_bones[(int)id].Pivot;
        private static float S(float p)=>2*p-1;
        private static float Smooth(float t){t=Math.Clamp(t,0,1);return t*t*(3-2*t);}

        internal Vector3 Point(Vector3 v)
        {
            var side=v.X>=0?1:-1;
            var shoulder=Bone(side>0?BodyBoneId.LeftUpperArm:BodyBoneId.RightUpperArm);
            var elbow=Bone(side>0?BodyBoneId.LeftForearm:BodyBoneId.RightForearm);
            var wrist=Bone(side>0?BodyBoneId.LeftHand:BodyBoneId.RightHand);
            var neck=Bone(BodyBoneId.Head);
            var axis=Vector3.Normalize(elbow-shoulder);
            var armMask=Smooth((MathF.Abs(v.X)-MathF.Abs(shoulder.X)*.68f)/.13f)*
                Smooth((shoulder.Y+.18f-v.Y)/.15f);
            var armDistance=Math.Max(0,Vector3.Dot(v-shoulder,axis));
            var armOffset=axis*armDistance*S(_p.ArmLength)*.48f;
            var lowerMask=Smooth(Vector3.Dot(v-elbow,axis)/.10f);
            var handMask=Smooth(Vector3.Dot(v-wrist,axis)/.045f);
            var armCentre=shoulder+axis*armDistance;
            var radial=v-armCentre;
            var fat=radial*(S(_p.ForearmMass)*.85f*lowerMask*(1-handMask)+S(_p.HandMass)*.95f*handMask);
            var result=v+(armOffset+fat)*armMask;
            var upper=Smooth(v.Y/.55f);
            var width=1+S(_p.Bulk)*.37f+S(_p.UpperBody)*.42f*upper;
            var depth=1+S(_p.Bulk)*.30f+S(_p.UpperBody)*.27f*upper;
            result.X*=width;result.Z*=depth;
            if(_bones.Count>(int)BodyBoneId.RightFoot)
            {
                var hip=Bone(side>0?BodyBoneId.LeftFemur:BodyBoneId.RightFemur);
                var ankle=Bone(side>0?BodyBoneId.LeftFoot:BodyBoneId.RightFoot);
                var legs=Smooth((hip.Y-v.Y)/.15f)*(1-armMask);
                var feet=Smooth((ankle.Y+.08f-v.Y)/.14f);
                var localX=v.X-hip.X;
                result.X+=localX*(S(_p.LegMass)*.58f*legs+S(_p.FootMass)*.65f*feet)*width;
                result.Z+=v.Z*(S(_p.LegMass)*.42f*legs+S(_p.FootMass)*.65f*feet)*depth;
            }
            var skull=Smooth((v.Y-neck.Y)/.065f);
            var front=Smooth(v.Z/.07f);
            var headY=v.Y-neck.Y;
            result.X+=v.X*S(_p.SkullWidth)*.45f*skull;
            result.Z+=v.Z*S(_p.SkullLength)*.45f*skull;
            result.Z+=front*skull*(.035f*S(_p.Brow)*Band(headY,.17f,.055f)+
                .045f*S(_p.Jaw)*Band(headY,.065f,.055f)+.045f*S(_p.Muzzle)*Band(headY,.105f,.065f));
            result.Y+=Math.Max(0,MathF.Abs(v.X)-.045f)*skull*S(_p.EarPoint)*.65f;
            result.Z+=S(_p.Hunch)*.26f*upper*upper;
            result.Y*=1+S(_p.Height)*.35f;
            return result;
        }

        private static float Band(float value,float centre,float radius)=>Smooth(1-Math.Abs(value-centre)/radius);
    }
}
