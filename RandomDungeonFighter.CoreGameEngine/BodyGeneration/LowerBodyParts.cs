using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

public sealed record LowerBodyParameters(PelvisMorphParameters Pelvis,LegMorphParameters LeftLeg,
    LegMorphParameters RightLeg,FootMorphParameters LeftFoot,FootMorphParameters RightFoot)
{
    public static LowerBodyParameters Neutral=>new(PelvisMorphParameters.Neutral,
        LegMorphParameters.Neutral,LegMorphParameters.Neutral,FootMorphParameters.Neutral,FootMorphParameters.Neutral);
}

internal sealed record LowerBodyParts(PelvisMesh Pelvis,LegMesh Left,LegMesh Right,FootMesh LeftFoot,FootMesh RightFoot)
{
    internal static LowerBodyParts Create(TorsoMesh torso,LowerBodyParameters p,HumanoidAnatomy? anatomy=null)
    {
        anatomy??=HumanoidAnatomy.Human;anatomy.Validate();
        var pelvis=PelvisMeshGenerator.Create(torso,p.Pelvis);
        var left=LegMeshGenerator.Create(pelvis,1,p.LeftLeg,anatomy.Left.Stance);
        var right=LegMeshGenerator.Create(pelvis,-1,p.RightLeg,anatomy.Right.Stance);
        return new(pelvis,left,right,FootMeshGenerator.Create(left,p.LeftFoot,anatomy.Left),FootMeshGenerator.Create(right,p.RightFoot,anatomy.Right));
    }

    internal IEnumerable<BodyBone> Bones()
    {
        yield return new(BodyBoneId.Pelvis,BodyBoneId.Root,(Pelvis.LeftPivot+Pelvis.RightPivot)*.5f);
        foreach(var b in LegBones(Left,BodyBoneId.LeftFemur,BodyBoneId.LeftTibia,BodyBoneId.LeftFibula,BodyBoneId.LeftFoot))
            yield return b;
        foreach(var b in LegBones(Right,BodyBoneId.RightFemur,BodyBoneId.RightTibia,BodyBoneId.RightFibula,BodyBoneId.RightFoot))
            yield return b;
    }

    private static IEnumerable<BodyBone> LegBones(LegMesh leg,BodyBoneId femur,BodyBoneId tibia,BodyBoneId fibula,BodyBoneId foot)
    {
        yield return new(femur,BodyBoneId.Pelvis,leg.Hip);
        yield return new(tibia,femur,leg.Knee);
        yield return new(fibula,tibia,Vector3.Lerp(leg.Knee,leg.Ankle,.12f)+Vector3.UnitX*leg.Side*.018f);
        yield return new(foot,tibia,leg.Ankle);
    }

    internal void Append(TorsoMesh torso,BodySkinWeight[] torsoWeights,List<SkinnedBodySection> sections,List<BodySeam> seams)
    {
        var pelvisRigid=BodySkinWeight.Rigid(BodyBoneId.Pelvis);
        var root=BodySkinWeight.Rigid(BodyBoneId.Root);
        var leftHip=BodySkinWeight.Blend(pelvisRigid,BodySkinWeight.Rigid(BodyBoneId.LeftFemur),.5f);
        var rightHip=BodySkinWeight.Blend(pelvisRigid,BodySkinWeight.Rigid(BodyBoneId.RightFemur),.5f);
        var pw=Pelvis.Mesh.Vertices.Select(p=>
        {
            var weight=BodySkinWeight.Blend(root,pelvisRigid,Smooth(-p.Y/.12f));
            var side=p.X>=0?Left:Right;
            var hip=p.X>=0?leftHip:rightHip;
            return BodySkinWeight.Blend(weight,hip,Smooth(1-Vector3.Distance(p,side.Hip)/.10f));
        }).ToArray();
        for(var i=0;i<Pelvis.Waist.Count;i++)pw[Pelvis.Waist[i]]=torsoWeights[torso.Waist[i]];
        foreach(var i in Pelvis.LeftHip)pw[i]=leftHip;
        foreach(var i in Pelvis.RightHip)pw[i]=rightHip;
        Add(BodySectionId.Pelvis,Pelvis.Mesh,pw);
        seams.Add(new(BodySectionId.Torso,torso.Waist,BodySectionId.Pelvis,Pelvis.Waist));
        AddLeg(Left,LeftFoot,leftHip,BodySectionId.LeftThigh,BodySectionId.LeftShin,BodySectionId.LeftFoot,
            BodyBoneId.LeftFemur,BodyBoneId.LeftTibia,BodyBoneId.LeftFoot,Pelvis.LeftHip);
        AddLeg(Right,RightFoot,rightHip,BodySectionId.RightThigh,BodySectionId.RightShin,BodySectionId.RightFoot,
            BodyBoneId.RightFemur,BodyBoneId.RightTibia,BodyBoneId.RightFoot,Pelvis.RightHip);

        void Add(BodySectionId id,MorphMesh mesh,BodySkinWeight[] weights)
        {
            if(weights.Length!=mesh.Vertices.Count)throw new ArgumentException("Invalid lower-body skin arrays.");
            sections.Add(new(id,mesh,Array.AsReadOnly(mesh.Normals(mesh.Vertices)),Array.AsReadOnly(weights)));
        }
        void AddLeg(LegMesh leg,FootMesh foot,BodySkinWeight hip,BodySectionId thigh,BodySectionId shin,BodySectionId footId,
            BodyBoneId femur,BodyBoneId tibia,BodyBoneId footBone,IReadOnlyList<int> hipLoop)
        {
            var upper=BodySkinWeight.Rigid(femur);var lower=BodySkinWeight.Rigid(tibia);var end=BodySkinWeight.Rigid(footBone);
            var knee=BodySkinWeight.Blend(upper,lower,.5f);
            var ankle=BodySkinWeight.Blend(lower,end,.5f);
            var u=RingWeights(leg.Upper,hip,upper,knee);
            var l=RingWeights(leg.Lower,knee,lower,ankle);
            var f=foot.Mesh.Vertices.Select(p=>BodySkinWeight.Blend(ankle,end,
                Smooth(Vector3.Distance(p,leg.Ankle)/.06f))).ToArray();
            foreach(var i in foot.Ankle)f[i]=ankle;
            Add(thigh,leg.Upper.Mesh,u);Add(shin,leg.Lower.Mesh,l);Add(footId,foot.Mesh,f);
            sections[^1]=sections[^1] with {DigitTips=Array.AsReadOnly(foot.Digits.Select(d=>d.FirstNewVertex+d.VertexCount-1).ToArray())};
            seams.Add(new(BodySectionId.Pelvis,hipLoop,thigh,leg.Upper.Start));
            seams.Add(new(thigh,leg.Upper.End,shin,leg.Lower.Start));
            seams.Add(new(shin,leg.Lower.End,footId,foot.Ankle));
        }
    }

    private static BodySkinWeight[] RingWeights(BodySectionMesh mesh,BodySkinWeight first,BodySkinWeight middle,BodySkinWeight last)
    {
        var n=mesh.Start.Count;var rows=mesh.Mesh.Vertices.Count/n;
        return mesh.Mesh.Vertices.Select((_,i)=>
        {
            var t=(i/n)/(float)(rows-1);
            return t<.25f?BodySkinWeight.Blend(first,middle,Smooth(t/.25f)):
                BodySkinWeight.Blend(middle,last,Smooth((t-.75f)/.25f));
        }).ToArray();
    }

    private static float Smooth(float x){var t=Math.Clamp(x,0,1);return t*t*(3-2*t);}
}
