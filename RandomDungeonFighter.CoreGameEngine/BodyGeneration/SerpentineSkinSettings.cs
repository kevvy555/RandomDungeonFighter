using System.Numerics;
using System.Text.Json;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration.Noise;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

public enum SerpentineScaleShape { Smooth,Oval,Diamond,Hexagonal }
public enum SerpentinePattern { Solid,Striped,Banded,Spotted,Mottled }

public sealed record SerpentineSkinSettings
{
    public SerpentineScaleShape ScaleShape {get;init;}=SerpentineScaleShape.Diamond;
    public SerpentinePattern Pattern {get;init;}=SerpentinePattern.Banded;
    public float ScaleSize {get;init;}=.055f;
    public float ScaleDepth {get;init;}=.4f;
    public float ScaleOverlap {get;init;}=.25f;
    public bool BellyPlates {get;init;}=true;
    public Vector3 Primary {get;init;}=new(.28f,.35f,.13f);
    public Vector3 Secondary {get;init;}=new(.10f,.14f,.055f);
    public Vector3 Belly {get;init;}=new(.66f,.57f,.32f);
    public float Roughness {get;init;}=.53f;
    public float Emission {get;init;}=0;

    public void Validate()
    {
        if(!Enum.IsDefined(ScaleShape)||!Enum.IsDefined(Pattern)||!float.IsFinite(ScaleSize)||ScaleSize<.005f||ScaleSize>.5f||
            !Colour(Primary)||!Colour(Secondary)||!Colour(Belly)||!float.IsFinite(Emission)||Emission<0||Emission>4)
            throw new ArgumentOutOfRangeException(nameof(SerpentineSkinSettings));
        LowerBodyMorphRange.Validate(ScaleDepth,ScaleOverlap,Roughness);
    }

    private static bool Colour(Vector3 c)=>MorphMesh.Finite(c)&&c.X>=0&&c.X<=1&&c.Y>=0&&c.Y<=1&&c.Z>=0&&c.Z<=1;
}

/// <summary>Immutable rest geometry key independent of pigmentation and animation.</summary>
public static class SerpentineGenerationKey
{
    public static string For(SerpentineParameters p)=>JsonSerializer.Serialize(new
    {
        Version=CreatureGenerationIdentity.CurrentVersion,
        NoiseVersion=SurfaceNoiseSampler.Version,
        p.Length,p.Width,p.Height,p.NeckFraction,p.NeckThickness,p.TailFraction,p.TailTaper,p.GirthPosition,
        p.BellyFlattening,p.SpineBones,p.Detail,p.Head,p.Extras,p.Identity,
        p.Noise.Enabled,p.Noise.ProtectJoints,p.Noise.Layers
    },new JsonSerializerOptions{IncludeFields=true});
}

/// <summary>Generation-time displacement uses the shared noise baker. Face
/// details and appendages are excluded from noise itself; shift each rigid
/// detail by its nearest compatible skin anchor's displacement.</summary>
public static class SerpentineSurface
{
    public static SerpentineGeometry Bake(SerpentineGeometry source)
    {
        var settings=source.Parameters.Noise;
        if(!settings.Active)return source;
        var skinNames=new[]{"SerpentineBody","Head","Jaw","Hood_L","Hood_R"};
        // Shared baker bounds a layer stack at 16. Bake the selected skin
        // sections while retaining original layer ordering without expansion.
        var skinSections=source.Geometry.Sections.Where(s=>skinNames.Contains(s.Name)).ToArray();
        var skinGeometry=new CreatureGeometry(source.Geometry.Skeleton,skinSections,source.Geometry.Seams);
        var baked=CreatureSurfaceBaker.Bake(skinGeometry,settings);
        var parts=source.Geometry.Sections.Select(s=>baked.Geometry.Sections.FirstOrDefault(x=>x.Index==s.Index)
            ??Follow(s,skinSections,baked.Geometry,source.Parameters.Resolution)).ToArray();
        return source with {Geometry=new CreatureGeometry(source.Geometry.Skeleton,parts,source.Geometry.Seams)};
    }

    private static IndexedBodySection Follow(IndexedBodySection part,IReadOnlyList<IndexedBodySection> original,CreatureGeometry baked,(int Rings,int Sectors) resolution)
    {
        var positions=part.Mesh.Vertices.ToArray();
        if(part.Name is "Spikes" or "Crest" or "Fins" or "Rattle")
        {
            // The batched body details are weighted at the spine. Match the
            // nearest surface coordinate for each vertex; a local approximation
            // for POC displacement rather than per-frame collision.
            var body=original.Single(s=>s.Name=="SerpentineBody");
            var displaced=baked.Section(body.Index);
            var ringRows=body.Mesh.Uvs.Count==body.Mesh.Vertices.Count;
            if(!ringRows)return part;
            var min=body.Mesh.Vertices.Min(v=>v.Z);var max=body.Mesh.Vertices.Max(v=>v.Z);
            for(var i=0;i<positions.Length;i++)
            {
                var t=Math.Clamp((positions[i].Z-min)/Math.Max(.0001f,max-min),0,1);
                var row=Math.Clamp((int)MathF.Round(t*(resolution.Rings-1)),0,resolution.Rings-1);
                var index=Enumerable.Range(row*resolution.Sectors,resolution.Sectors)
                    .MinBy(j=>Vector3.DistanceSquared(body.Mesh.Vertices[j],positions[i]));
                positions[i]+=displaced.Mesh.Vertices[index]-body.Mesh.Vertices[index];
            }
        }
        else
        {
            var candidate=original.Single(s=>s.Name==((part.Name.StartsWith("Tongue",StringComparison.Ordinal))?"Jaw":"Head"));
            var centre=positions.Aggregate(Vector3.Zero,(sum,v)=>sum+v)/positions.Length;
            var index=Enumerable.Range(0,candidate.Mesh.Vertices.Count).MinBy(i=>Vector3.DistanceSquared(candidate.Mesh.Vertices[i],centre));
            var delta=baked.Section(candidate.Index).Mesh.Vertices[index]-candidate.Mesh.Vertices[index];
            for(var i=0;i<positions.Length;i++)positions[i]+=delta;
        }
        var mesh=new MorphMesh(positions,part.Mesh.Indices,part.Mesh.Uvs);
        return part with {Mesh=mesh,Normals=Array.AsReadOnly(mesh.Normals(mesh.Vertices))};
    }
}
