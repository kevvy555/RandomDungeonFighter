using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

/// <summary>Shared curved, tapered solid loft for horns, claws, fangs, tusks
/// and surface spikes. All sizes are metres; the frame follows the curve.</summary>
public static class CurvedAttachmentMesh
{
    public static MorphMesh Create(Vector3 origin,Vector3 axis,Vector3 bend,float length,float radius,
        float radians,float ridge=0,float spiral=0,int rows=24,int sectors=16)
    {
        if(!MorphMesh.Finite(origin)||!MorphMesh.Finite(axis)||!MorphMesh.Finite(bend)||
            axis.LengthSquared()<1e-8f||bend.LengthSquared()<1e-8f||!float.IsFinite(length)||!float.IsFinite(radius)||
            length<=0||radius<=0||!float.IsFinite(radians)||Math.Abs(radians)>5.3f||
            !float.IsFinite(ridge)||ridge<0||ridge>1||!float.IsFinite(spiral)||Math.Abs(spiral)>1||
            rows is <4 or >64||sectors is <8 or >32)throw new ArgumentOutOfRangeException(nameof(length));
        // Keep a tapered tube narrower than its local bend radius.
        if(Math.Abs(radians)>.001f)radius=Math.Min(radius,length/Math.Abs(radians)*.72f);
        axis=Vector3.Normalize(axis);
        bend-=axis*Vector3.Dot(bend,axis);
        if(bend.LengthSquared()<1e-8f)throw new ArgumentException("Curve axes must be distinct.");
        bend=Vector3.Normalize(bend);
        var binormal=Vector3.Normalize(Vector3.Cross(axis,bend));
        var rings=new List<BodyMeshRing>();
        for(var i=0;i<=rows;i++)
        {
            var t=i/(float)rows;var angle=radians*t;
            var centre=Math.Abs(radians)<.0001f?origin+axis*length*t:
                origin+(axis*MathF.Sin(angle)+bend*(1-MathF.Cos(angle)))*(length/radians);
            centre+=binormal*(spiral*length*t*.35f);
            var tangent=Vector3.Normalize(axis*MathF.Cos(angle)+bend*MathF.Sin(angle)+binormal*(spiral*.35f));
            var u=Vector3.Normalize(Vector3.Cross(binormal,tangent));var v=Vector3.Cross(tangent,u);
            var taper=MathF.Pow(1-t,.8f)*.96f+.04f;
            var rib=1+ridge*.12f*MathF.Sin(MathF.Tau*t*7);
            rings.Add(new(centre,u*(radius*taper*rib),v*(radius*taper*rib*.87f)));
        }
        return BodySectionLoft.Build(rings,sectors,true,true).Mesh;
    }
}

/// <summary>Merge independently anchored rigid/weighted detail into one
/// section per material family rather than one native object per decoration.</summary>
internal sealed class AttachmentMeshBatch
{
    private readonly List<Vector3> _vertices=[];
    private readonly List<int> _indices=[];
    private readonly List<BodySkinWeight> _weights=[];
    internal void Add(MorphMesh mesh,BodySkinWeight weight)
    {
        var start=_vertices.Count;_vertices.AddRange(mesh.Vertices);
        _indices.AddRange(mesh.Indices.Select(i=>i+start));
        _weights.AddRange(Enumerable.Repeat(weight,mesh.Vertices.Count));
    }
    internal void Append(CreatureAssembly assembly,string name)
    {
        if(_vertices.Count==0)return;
        assembly.Section(name,new MorphMesh(_vertices,_indices),_weights.ToArray());
    }
}
