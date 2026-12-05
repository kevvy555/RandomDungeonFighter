using MineIT.WorldGeneration.Coordinates.Geometry;

namespace WorldEngine.Terrain;

public readonly record struct DensityRayHit(double Distance,Vector3D Position,Vector3D Normal,long Revision);

/// <summary>Finite ray against the actual triangulated revision, not sphere tracing an approximate SDF.
/// Thin features below the mesh sampling resolution cannot be recovered by this query.</summary>
public static class DensityMeshRaycast
{
    public static DensityRayHit? Cast(DensityMesh mesh,Vector3D origin,Vector3D direction,double maximumDistance)
    {
        ArgumentNullException.ThrowIfNull(mesh);
        static bool Finite(Vector3D p)=>double.IsFinite(p.X)&&double.IsFinite(p.Y)&&double.IsFinite(p.Z);
        if(!Finite(origin)||!Finite(direction)||direction.LengthSquared()<1e-24||
            !double.IsFinite(maximumDistance)||maximumDistance<0)throw new ArgumentOutOfRangeException(nameof(direction));
        var ray=direction.Normalize();double best=maximumDistance;DensityRayHit? hit=null;
        for(int i=0;i<mesh.Indices.Length;i+=3)
        {
            var a=mesh.Vertices[mesh.Indices[i]];var b=mesh.Vertices[mesh.Indices[i+1]];var c=mesh.Vertices[mesh.Indices[i+2]];
            var ab=b-a;var ac=c-a;var p=Vector3D.Cross(ray,ac);
            double det=Vector3D.Dot(ab,p);
            if(Math.Abs(det)<1e-12)continue;
            var t=origin-a;var u=Vector3D.Dot(t,p)/det;
            if(u<0||u>1)continue;
            var q=Vector3D.Cross(t,ab);var v=Vector3D.Dot(ray,q)/det;
            if(v<0||u+v>1)continue;
            var d=Vector3D.Dot(ac,q)/det;
            if(d<0||d>best)continue;
            best=d;hit=new(d,origin+ray*d,Vector3D.Cross(ab,ac).Normalize(),mesh.Revision);
        }
        return hit;
    }
}
