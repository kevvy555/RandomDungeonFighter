using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

public static class OvalHeadGenerator
{
    public static MorphMesh Create(int rings=64,int sectors=80)
    {
        if(rings<16||rings>256||sectors<24||sectors>256)throw new ArgumentOutOfRangeException(nameof(rings));
        var v=new List<Vector3>{Vector3.UnitY};
        var indices=new List<int>();
        for(var r=1;r<rings;r++)
        {
            var theta=MathF.PI*r/rings;
            for(var s=0;s<sectors;s++)
            {
                var phi=MathF.Tau*s/sectors;
                v.Add(new(.72f*MathF.Sin(theta)*MathF.Sin(phi),MathF.Cos(theta),
                    .68f*MathF.Sin(theta)*MathF.Cos(phi)));
            }
        }
        var bottom=v.Count;
        v.Add(-Vector3.UnitY);
        int Ring(int r,int s)=>1+(r-1)*sectors+s%sectors;
        void Face(int a,int b,int c)
        {
            // Check against the ellipsoid's outward direction, not an assumed latitude winding.
            var center=(v[a]+v[b]+v[c])/3;
            if(Vector3.Dot(Vector3.Cross(v[b]-v[a],v[c]-v[a]),center)>0)(b,c)=(c,b);
            indices.AddRange([a,b,c]);
        }
        for(var s=0;s<sectors;s++)
        {
            Face(0,Ring(1,s),Ring(1,s+1));
            for(var r=1;r<rings-1;r++)
            {
                var a=Ring(r,s);var b=Ring(r,s+1);var c=Ring(r+1,s);var d=Ring(r+1,s+1);
                Face(a,b,c);Face(b,d,c);
            }
            Face(Ring(rings-1,s),bottom,Ring(rings-1,s+1));
        }
        return new MorphMesh(v,indices);
    }
}
