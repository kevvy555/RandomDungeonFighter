using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

public sealed record AttachedHeadMesh(MorphMesh Mesh,IReadOnlyList<Vector3> Normals,
    Vector3 RestCenter,float Scale,IReadOnlyList<int> NeckBoundary,int RetainedHeadVertices)
{
    public Vector3 RestPosition(int index)=>RestCenter+Mesh.Vertices[index]*Scale;

    public bool RetainsTriangle(MorphMesh original,int triangle)
    {
        var i=triangle*3;
        return original.Indices[i]<RetainedHeadVertices&&original.Indices[i+1]<RetainedHeadVertices&&
            original.Indices[i+2]<RetainedHeadVertices;
    }
}

/// <summary>Procedural oval head attachment. Preserve the existing facial
/// vertices and triangles above a lower cut ring; stitch the differing angular
/// resolutions to the exact neck boundary without overlapping closed surfaces.
/// Arbitrary imported topology is explicitly not cut by this method.</summary>
public static class ProceduralHeadAttachment
{
    private const int HeadRows=64,HeadSectors=80,CutRow=54;

    public static AttachedHeadMesh Create(HeadMorphModel model,HeadParameters parameters,UpperBodyGeometry body)
    {
        ArgumentNullException.ThrowIfNull(model);ArgumentNullException.ThrowIfNull(body);
        parameters.Validate();
        if(model.Imported||model.Source.Vertices.Count!=2+(HeadRows-1)*HeadSectors)
            throw new ArgumentException("Head attachment requires the canonical procedural oval topology.");
        var morphed=model.Blend(parameters);
        var start=1+(CutRow-1)*HeadSectors;
        var retained=start+HeadSectors;
        var upper=Enumerable.Range(start,HeadSectors).ToArray();
        var scale=.12f*parameters.Scale;
        var minimum=upper.Min(i=>morphed[i].Y);
        var center=body.Neck.Top+Vector3.UnitY*(.012f-minimum*scale);
        var neck=body.Section(BodySectionId.Neck);
        var neckIndices=body.Neck.Section.End;
        var vertices=morphed.Take(retained).ToList();
        var lower=neckIndices.Select(i=>
        {
            var index=vertices.Count;vertices.Add((neck.Mesh.Vertices[i]-center)/scale);return index;
        }).ToArray();
        var indices=new List<int>();
        for(var i=0;i<model.Source.Indices.Count;i+=3)
        {
            var a=model.Source.Indices[i];var b=model.Source.Indices[i+1];var c=model.Source.Indices[i+2];
            if(a<retained&&b<retained&&c<retained)indices.AddRange([a,b,c]);
        }
        Stitch(lower,upper,indices);
        var mesh=new MorphMesh(vertices,indices);
        var normals=mesh.Normals(mesh.Vertices);
        for(var i=0;i<lower.Length;i++)normals[lower[i]]=neck.Normals[neckIndices[i]];
        return new AttachedHeadMesh(mesh,Array.AsReadOnly(normals),center,scale,Array.AsReadOnly(lower),retained);
    }

    private static void Stitch(int[] lower,int[] upper,List<int> indices)
    {
        var a=0;var b=0;
        while(a<lower.Length||b<upper.Length)
        {
            var lo=lower[a%lower.Length];var hi=upper[b%upper.Length];
            // Compare integer fractions, avoiding floating rounding and
            // advancing each ordered ring exactly once around the seam.
            var nextLo=(a+1)*upper.Length;var nextHi=(b+1)*lower.Length;
            if(a<lower.Length&&(b==upper.Length||nextLo<=nextHi))
            {
                indices.AddRange([lo,hi,lower[(a+1)%lower.Length]]);a++;
            }
            else
            {
                indices.AddRange([lo,hi,upper[(b+1)%upper.Length]]);b++;
            }
        }
    }
}
