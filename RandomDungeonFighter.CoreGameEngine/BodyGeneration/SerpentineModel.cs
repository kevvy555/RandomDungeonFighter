using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

public sealed record SerpentineGeometry(CreatureGeometry Geometry,SerpentineParameters Parameters,
    SplineAnatomyMesh Loft);

/// <summary>Initial continuous body and indexed spine. Rest body extends from
/// head/neck at Z=0 toward the tail on +Z; poses never regenerate this mesh.</summary>
public static class SerpentineModel
{
    public static SerpentineGeometry Generate(SerpentineParameters p)
    {
        ArgumentNullException.ThrowIfNull(p);p.Validate();
        var (rings,sectors)=p.Resolution;
        var path=new SplineCrossSection[rings];
        for(var i=0;i<rings;i++)
        {
            var t=(float)i/(rings-1);var r=Radius(p,t);
            path[i]=new(new(0,p.Height*.5f,p.Length*t),p.Width*.5f*r,
                p.Height*.5f*r);
        }
        var loft=SplineAnatomy.Build(path,sectors,false,true);
        loft=loft with {Mesh=FlattenBelly(loft,p)};
        var a=new CreatureAssembly();
        for(var i=0;i<p.SpineBones;i++)
            a.Bone("Spine_"+i,i==0?null:i-1,new(0,p.Height*.5f,p.Length*i/(p.SpineBones-1)));
        var body=a.Section("SerpentineBody",loft.Mesh,loft.Longitudinal.Select(t=>Weight(p.SpineBones,t)).ToArray());
        SerpentineHeadGenerator.Add(a,p,loft,body,sectors);
        SerpentineAttachmentGenerator.Add(a,p,loft,sectors);
        return new(a.Build(),p,loft);
    }

    private static MorphMesh FlattenBelly(SplineAnatomyMesh loft,SerpentineParameters p)
    {
        if(p.BellyFlattening==0)return loft.Mesh;
        var centre=p.Height*.5f;
        var vertices=loft.Mesh.Vertices.Select((v,i)=>
        {
            var t=loft.Longitudinal[i];var fade=Smooth(Math.Clamp(t/p.NeckFraction,0,1));
            var offset=v.Y-centre;
            if(fade==0)return v;
            return offset<0?v with {Y=centre+offset*(1-p.BellyFlattening*fade)}:v;
        });
        return new MorphMesh(vertices,loft.Mesh.Indices,loft.Mesh.Uvs);
    }

    private static float Radius(SerpentineParameters p,float t)
    {
        if(t<=p.GirthPosition)
        {
            var neckEnd=Math.Min(p.NeckFraction,p.GirthPosition);
            if(t<=neckEnd)return Mix(p.NeckThickness,.78f,Smooth(t/neckEnd));
            return Mix(.78f,1,Smooth((t-neckEnd)/Math.Max(.0001f,p.GirthPosition-neckEnd)));
        }
        var tailStart=1-p.TailFraction;
        if(t<=tailStart)return Mix(1,.76f,Smooth((t-p.GirthPosition)/Math.Max(.0001f,tailStart-p.GirthPosition)));
        return Math.Max(.035f,.76f*MathF.Pow(1-(t-tailStart)/p.TailFraction,p.TailTaper));
    }

    private static float Mix(float a,float b,float t)=>a+(b-a)*t;
    private static float Smooth(float t)=>t*t*(3-2*t);

    internal static BodySkinWeight Weight(int count,float t)
    {
        var position=Math.Clamp(t,0,1)*(count-1);
        var first=(int)MathF.Floor(position);var second=Math.Min(first+1,count-1);
        return BodySkinWeight.Blend(BodySkinWeight.Rigid(first),BodySkinWeight.Rigid(second),position-first);
    }
}
