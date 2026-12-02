using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

public enum BodySectionId { Torso,Neck,LeftUpperArm,LeftForearm,LeftHand,RightUpperArm,RightForearm,RightHand, Pelvis,LeftThigh,LeftShin,LeftFoot,RightThigh,RightShin,RightFoot }

public sealed record UpperBodyParameters(IReadOnlyDictionary<TorsoMorph,float> Torso,
    NeckMorphParameters Neck,ArmMorphParameters LeftArm,ArmMorphParameters RightArm,
    HandMorphParameters LeftHand,HandMorphParameters RightHand)
{
    public LowerBodyParameters? Lower {get;init;}
    public static UpperBodyParameters Neutral=>new(new Dictionary<TorsoMorph,float>(),NeckMorphParameters.Neutral,
        ArmMorphParameters.Neutral,ArmMorphParameters.Neutral,HandMorphParameters.Neutral,HandMorphParameters.Neutral);
}

public sealed record SkinnedBodySection(BodySectionId Id,MorphMesh Mesh,
    IReadOnlyList<Vector3> Normals,IReadOnlyList<BodySkinWeight> Weights);

public sealed record BodySeam(BodySectionId First,IReadOnlyList<int> FirstIndices,
    BodySectionId Second,IReadOnlyList<int> SecondIndices);

public sealed record UpperBodyGeometry(UpperBodySkeleton Skeleton,IReadOnlyList<SkinnedBodySection> Sections,
    IReadOnlyList<BodySeam> Seams,NeckMesh Neck)
{
    public SkinnedBodySection Section(BodySectionId id)=>Sections.Single(s=>s.Id==id);
    public int TriangleCount=>Sections.Sum(s=>s.Mesh.TriangleCount);
}

/// <summary>Assembles independent POC surfaces, native-ready rest weights and
/// shared seam normals; never changes authoritative game anatomy.</summary>
public sealed class UpperBodyModel
{
    private readonly TorsoMorphModel _torso=new();
    private readonly TorsoMorphModel _openTorso=new(TorsoMeshGenerator.Create(true));

    public UpperBodyGeometry Generate(UpperBodyParameters p)
    {
        ArgumentNullException.ThrowIfNull(p);
        var torso=(p.Lower is null?_torso:_openTorso).Generate(p.Torso);
        var neck=NeckMeshGenerator.Create(torso,p.Neck);
        var left=ArmMeshGenerator.Create(torso,1,p.LeftArm);
        var right=ArmMeshGenerator.Create(torso,-1,p.RightArm);
        var lowerBody=p.Lower is null?null:LowerBodyParts.Create(torso,p.Lower);
        var skeleton=UpperBodySkeleton.Create(neck,left,right,lowerBody?.Bones());
        var sections=new List<SkinnedBodySection>();
        var seams=new List<BodySeam>();
        var torsoWeights=UpperBodyWeights.Torso(torso,neck,left,right);
        Add(BodySectionId.Torso,torso.Mesh,torsoWeights);
        Add(BodySectionId.Neck,neck.Section.Mesh,UpperBodyWeights.Neck(neck,
            torso.Neck.Select(i=>torsoWeights[i]).ToArray()));
        seams.Add(new(BodySectionId.Torso,torso.Neck,BodySectionId.Neck,neck.Section.Start));
        AddArm(left,p.LeftHand,torso.LeftShoulder,BodySectionId.LeftUpperArm,BodySectionId.LeftForearm,BodySectionId.LeftHand);
        AddArm(right,p.RightHand,torso.RightShoulder,BodySectionId.RightUpperArm,BodySectionId.RightForearm,BodySectionId.RightHand);
        lowerBody?.Append(torso,torsoWeights,sections,seams);
        var aligned=AlignNormals(sections,seams);
        return new UpperBodyGeometry(skeleton,Array.AsReadOnly(aligned),seams.AsReadOnly(),neck);

        void Add(BodySectionId id,MorphMesh mesh,BodySkinWeight[] weights)
        {
            if(mesh.Vertices.Count!=weights.Length)throw new InvalidOperationException("Skin vertex count differs.");
            sections.Add(new(id,mesh,Array.AsReadOnly(mesh.Normals(mesh.Vertices)),Array.AsReadOnly(weights)));
        }

        void AddArm(ArmMesh arm,HandMorphParameters hp,IReadOnlyList<int> socket,BodySectionId upper,BodySectionId lower,BodySectionId handId)
        {
            var hand=HandMeshGenerator.Create(arm,hp);
            var skin=UpperBodyWeights.Arm(arm,hand,socket.Select(i=>torsoWeights[i]).ToArray());
            Add(upper,arm.Upper.Mesh,skin.Upper);Add(lower,arm.Forearm.Mesh,skin.Forearm);Add(handId,hand.Mesh,skin.Hand);
            seams.Add(new(BodySectionId.Torso,socket,upper,arm.Upper.Start));
            seams.Add(new(upper,arm.Upper.End,lower,arm.Forearm.Start));
            seams.Add(new(lower,arm.Forearm.End,handId,hand.Wrist));
        }
    }

    internal static SkinnedBodySection[] AlignNormals(IReadOnlyList<SkinnedBodySection> sections,IReadOnlyList<BodySeam> seams)
    {
        var normals=sections.ToDictionary(s=>s.Id,s=>s.Normals.ToArray());
        foreach(var seam in seams)
        {
            var a=sections.Single(s=>s.Id==seam.First);var b=sections.Single(s=>s.Id==seam.Second);
            if(seam.FirstIndices.Count!=seam.SecondIndices.Count)throw new InvalidOperationException("Seam count differs.");
            for(var i=0;i<seam.FirstIndices.Count;i++)
            {
                var x=seam.FirstIndices[i];var y=seam.SecondIndices[i];
                if(a.Mesh.Vertices[x]!=b.Mesh.Vertices[y]||!a.Weights[x].Influences.SequenceEqual(b.Weights[y].Influences))
                    throw new InvalidOperationException("Rest seam or skin weights differ.");
                var n=normals[a.Id][x]+normals[b.Id][y];
                var shared=n.LengthSquared()>1e-12f?Vector3.Normalize(n):normals[a.Id][x];
                normals[a.Id][x]=shared;normals[b.Id][y]=shared;
            }
        }
        return sections.Select(s=>s.Normals.SequenceEqual(normals[s.Id])?s:
            s with {Normals=Array.AsReadOnly(normals[s.Id])}).ToArray();
    }
}
