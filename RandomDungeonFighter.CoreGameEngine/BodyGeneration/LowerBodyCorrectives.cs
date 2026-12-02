using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

/// <summary>Bounded joint volume support. Shared knee and ankle points receive
/// identical offsets on both adjacent surfaces before native skinning.</summary>
internal static class LowerBodyCorrectives
{
    internal static bool Active(UpperBodyPose p)=>p.LeftLeg.KneeFlexion!=0||p.RightLeg.KneeFlexion!=0||
        p.LeftLeg.AnkleFlexion!=0||p.RightLeg.AnkleFlexion!=0||p.LeftLeg.AnkleRoll!=0||p.RightLeg.AnkleRoll!=0;

    internal static SkinnedBodySection Apply(UpperBodyGeometry geometry,SkinnedBodySection section,UpperBodyPose pose)
    {
        var left=section.Id is BodySectionId.LeftThigh or BodySectionId.LeftShin or BodySectionId.LeftFoot;
        if(!left&&section.Id is not (BodySectionId.RightThigh or BodySectionId.RightShin or BodySectionId.RightFoot))return section;
        var p=left?pose.LeftLeg:pose.RightLeg;
        var knee=geometry.Skeleton.Bones[(int)(left?BodyBoneId.LeftTibia:BodyBoneId.RightTibia)].Pivot;
        var ankle=geometry.Skeleton.Bones[(int)(left?BodyBoneId.LeftFoot:BodyBoneId.RightFoot)].Pivot;
        var kneeStrength=.24f*MathF.Pow(MathF.Sin(p.KneeFlexion*MathF.PI/360),2);
        var ankleStrength=.15f*MathF.Pow(MathF.Sin(MathF.Max(MathF.Abs(p.AnkleFlexion),MathF.Abs(p.AnkleRoll))*MathF.PI/180),2);
        if(kneeStrength==0&&ankleStrength==0)return section;
        var positions=section.Mesh.Vertices.Select(v=>v+Offset(v,knee,.09f,kneeStrength)+Offset(v,ankle,.06f,ankleStrength)).ToArray();
        var mesh=new MorphMesh(positions,section.Mesh.Indices,section.Mesh.Uvs);
        return section with {Mesh=mesh,Normals=Array.AsReadOnly(mesh.Normals(mesh.Vertices))};
    }

    private static Vector3 Offset(Vector3 v,Vector3 pivot,float range,float strength)
    {
        var radial=v-pivot;
        var t=Math.Clamp(1-radial.Length()/range,0,1);
        return radial*(strength*t*t*(3-2*t));
    }
}
