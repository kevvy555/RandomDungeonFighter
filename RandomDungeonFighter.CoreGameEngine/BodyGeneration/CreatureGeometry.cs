using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

public sealed record IndexedBodySection(int Index,string Name,MorphMesh Mesh,
    IReadOnlyList<Vector3> Normals,IReadOnlyList<BodySkinWeight> Weights)
{
    public IReadOnlyList<int> DigitTips {get;init;}=[];

    public static IndexedBodySection FromHumanoid(SkinnedBodySection s)
        =>new((int)s.Id,s.Id.ToString(),s.Mesh,s.Normals,s.Weights) {DigitTips=s.DigitTips};
}

public sealed record IndexedBodySeam(int First,IReadOnlyList<int> FirstIndices,
    int Second,IReadOnlyList<int> SecondIndices)
{
    public static IndexedBodySeam FromHumanoid(BodySeam s)
        =>new((int)s.First,s.FirstIndices,(int)s.Second,s.SecondIndices);
}

/// <summary>Reusable creature mesh assembly. Section identifiers are local to
/// the structural configuration and do not depend on humanoid anatomical enums.</summary>
public sealed class CreatureGeometry
{
    public IndexedBodySkeleton Skeleton {get;}
    public IReadOnlyList<IndexedBodySection> Sections {get;}
    public IReadOnlyList<IndexedBodySeam> Seams {get;}
    public int TriangleCount=>Sections.Sum(s=>s.Mesh.TriangleCount);

    public CreatureGeometry(IndexedBodySkeleton skeleton,IEnumerable<IndexedBodySection> sections,
        IEnumerable<IndexedBodySeam> seams)
    {
        Skeleton=skeleton??throw new ArgumentNullException(nameof(skeleton));
        ArgumentNullException.ThrowIfNull(sections);ArgumentNullException.ThrowIfNull(seams);
        var parts=sections.ToArray();var joins=seams.ToArray();
        if(parts.Length==0||parts.Any(s=>s is null||s.Index<0||string.IsNullOrWhiteSpace(s.Name))||
            parts.Select(s=>s.Index).Distinct().Count()!=parts.Length||
            parts.Select(s=>s.Name).Distinct(StringComparer.Ordinal).Count()!=parts.Length)
            throw new ArgumentException("Invalid creature section identities.",nameof(sections));
        foreach(var s in parts)
        {
            if(s.Mesh.Vertices.Count!=s.Weights.Count||s.Mesh.Vertices.Count!=s.Normals.Count||
                s.Normals.Any(n=>!MorphMesh.Finite(n))||s.DigitTips.Any(i=>i<0||i>=s.Mesh.Vertices.Count)||
                s.Weights.Any(w=>w.Influences.Any(i=>i.BoneIndex<0||i.BoneIndex>=skeleton.Bones.Count)))
                throw new ArgumentException("Creature section skin arrays do not match skeleton.",nameof(sections));
        }
        Sections=Array.AsReadOnly(AlignNormals(parts,joins));
        Seams=Array.AsReadOnly(joins);
    }

    public IndexedBodySection Section(int index)=>Sections.Single(s=>s.Index==index);

    /// <summary>Align exact rest-space boundaries. Reused by the typed humanoid
    /// geometry adapter and any creature assembled from independent sections.</summary>
    internal static IndexedBodySection[] AlignNormals(IReadOnlyList<IndexedBodySection> sections,
        IReadOnlyList<IndexedBodySeam> seams)
    {
        var byId=sections.ToDictionary(s=>s.Index);
        var normals=sections.ToDictionary(s=>s.Index,s=>s.Normals.ToArray());
        foreach(var seam in seams)
        {
            if(!byId.TryGetValue(seam.First,out var a)||!byId.TryGetValue(seam.Second,out var b)||
                seam.First==seam.Second||seam.FirstIndices.Count!=seam.SecondIndices.Count)
                throw new InvalidOperationException("Invalid section seam.");
            for(var i=0;i<seam.FirstIndices.Count;i++)
            {
                var x=seam.FirstIndices[i];var y=seam.SecondIndices[i];
                if(x<0||x>=a.Mesh.Vertices.Count||y<0||y>=b.Mesh.Vertices.Count||
                    a.Mesh.Vertices[x]!=b.Mesh.Vertices[y]||
                    !a.Weights[x].Influences.SequenceEqual(b.Weights[y].Influences))
                    throw new InvalidOperationException("Rest seam or skin weights differ.");
                var n=normals[a.Index][x]+normals[b.Index][y];
                var shared=n.LengthSquared()>1e-12f?Vector3.Normalize(n):normals[a.Index][x];
                normals[a.Index][x]=shared;normals[b.Index][y]=shared;
            }
        }
        return sections.Select(s=>s.Normals.SequenceEqual(normals[s.Index])?s:
            s with {Normals=Array.AsReadOnly(normals[s.Index])}).ToArray();
    }

    public static CreatureGeometry FromHumanoid(UpperBodyGeometry geometry)
    {
        ArgumentNullException.ThrowIfNull(geometry);
        return new(geometry.Skeleton.Indexed,geometry.Sections.Select(IndexedBodySection.FromHumanoid),
            geometry.Seams.Select(IndexedBodySeam.FromHumanoid));
    }
}
