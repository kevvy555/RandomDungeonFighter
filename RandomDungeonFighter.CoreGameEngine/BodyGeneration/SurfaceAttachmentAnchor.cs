using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

/// <summary>Stable named vertex landmark, resolved only against matching
/// topology. A vertex anchor inherits its exact skin weights, rather than
/// approximating the pose of a barycentric point with averaged weights.</summary>
public readonly record struct SurfaceAttachmentAnchor(string Section,int Vertex)
{
    public ResolvedAttachmentAnchor Resolve(CreatureGeometry geometry)
    {
        var name=Section;
        var part=geometry.Sections.Single(s=>s.Name==name);
        if(Vertex<0||Vertex>=part.Mesh.Vertices.Count)throw new ArgumentOutOfRangeException(nameof(Vertex));
        var p=part.Mesh.Vertices[Vertex];var n=part.Normals[Vertex];
        var tangent=Vector3.Normalize(Vector3.Cross(n,Math.Abs(n.Y)<.9f?Vector3.UnitY:Vector3.UnitX));
        return new(p,n,tangent,part.Weights[Vertex]);
    }

    public static SurfaceAttachmentAnchor Nearest(IndexedBodySection section,Vector3 target,Func<int,bool>? eligible=null)
    {
        if(!MorphMesh.Finite(target))throw new ArgumentOutOfRangeException(nameof(target));
        var index=Enumerable.Range(0,section.Mesh.Vertices.Count).Where(i=>eligible?.Invoke(i)??true)
            .MinBy(i=>Vector3.DistanceSquared(section.Mesh.Vertices[i],target));
        return new(section.Name,index);
    }
}

public sealed record ResolvedAttachmentAnchor(Vector3 Position,Vector3 Normal,Vector3 Tangent,BodySkinWeight Weight)
{
    public Vector3 PosedPosition(IReadOnlyList<Matrix4x4> skin)=>Weight.Position(Position,skin);
}
