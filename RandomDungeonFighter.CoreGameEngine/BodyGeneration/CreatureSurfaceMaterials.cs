using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration.Noise;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

public enum CreatureSurfaceMaterial { Clay,Organic,Reptilian,Stone,MoltenRock,Ice,Metal,Chitin }

/// <summary>Engine-independent regional surface appearance. RGB values are
/// linear normalized colours; emission is a multiplier. Geometry settings
/// and surface field seeds remain independent of material colour changes.</summary>
public sealed record SurfaceMaterialStyle(CreatureSurfaceMaterial Kind,Vector3 Colour,
    float Roughness=.75f,float Metallic=0,float DetailFrequency=12,
    Vector3 EmissionColour=default,float EmissionStrength=0,float CrackWidth=.18f,float ReliefStrength=.35f)
{
    public static SurfaceMaterialStyle Clay {get;}=new(CreatureSurfaceMaterial.Clay,new(.65f,.69f,.73f),.85f);

    public void Validate()
    {
        if(!Enum.IsDefined(Kind)||!ColourValid(Colour)||!ColourValid(EmissionColour)||
            !float.IsFinite(DetailFrequency)||DetailFrequency<.01f||DetailFrequency>100||
            !float.IsFinite(EmissionStrength)||EmissionStrength<0||EmissionStrength>12)
            throw new ArgumentOutOfRangeException(nameof(SurfaceMaterialStyle));
        LowerBodyMorphRange.Validate(Roughness,Metallic,CrackWidth,ReliefStrength);
    }

    public static SurfaceMaterialStyle Preset(CreatureSurfaceMaterial kind)=>kind switch
    {
        CreatureSurfaceMaterial.Clay=>Clay,
        CreatureSurfaceMaterial.Organic=>new(kind,new(.58f,.32f,.22f),.67f),
        CreatureSurfaceMaterial.Reptilian=>new(kind,new(.18f,.37f,.22f),.53f,DetailFrequency:28),
        CreatureSurfaceMaterial.Stone=>new(kind,new(.26f,.29f,.33f),.90f,DetailFrequency:10),
        CreatureSurfaceMaterial.MoltenRock=>new(kind,new(.095f,.055f,.04f),.84f,DetailFrequency:9,
            EmissionColour:new(1,.19f,.015f),EmissionStrength:4,CrackWidth:.22f),
        CreatureSurfaceMaterial.Ice=>new(kind,new(.27f,.62f,.82f),.24f,DetailFrequency:11,
            EmissionColour:new(.14f,.49f,.85f),EmissionStrength:.25f),
        CreatureSurfaceMaterial.Metal=>new(kind,new(.39f,.43f,.47f),.35f,.86f),
        CreatureSurfaceMaterial.Chitin=>new(kind,new(.22f,.095f,.065f),.45f,DetailFrequency:23),
        _=>throw new ArgumentOutOfRangeException(nameof(kind))
    };

    private static bool ColourValid(Vector3 c)=>MorphMesh.Finite(c)&&
        c.X>=0&&c.X<=1&&c.Y>=0&&c.Y<=1&&c.Z>=0&&c.Z<=1;
}

public sealed record RegionalSurfaceMaterial(string Region,SurfaceMaterialStyle Style);

public sealed class CreatureMaterialSettings
{
    public SurfaceMaterialStyle Default {get;}
    public IReadOnlyList<RegionalSurfaceMaterial> Regions {get;}
    public int Seed {get;}
    public static CreatureMaterialSettings Clay {get;}=new(SurfaceMaterialStyle.Clay,[],42);

    public CreatureMaterialSettings(SurfaceMaterialStyle style,IEnumerable<RegionalSurfaceMaterial> regions,int seed)
    {
        ArgumentNullException.ThrowIfNull(style);ArgumentNullException.ThrowIfNull(regions);style.Validate();
        var list=regions.ToArray();
        if(list.Length>256||list.Any(r=>r is null||string.IsNullOrWhiteSpace(r.Region)||r.Style is null)||
            list.Select(r=>r.Region).Distinct(StringComparer.Ordinal).Count()!=list.Length)
            throw new ArgumentException("Invalid regional surface materials.",nameof(regions));
        foreach(var r in list)r.Style.Validate();
        Default=style;Regions=Array.AsReadOnly(list);Seed=seed;
    }

    public SurfaceMaterialStyle For(string section)=>Regions.Where(r=>CreatureSurfaceRegions.Matches(r.Region,section))
        .OrderByDescending(r=>r.Region==section).ThenByDescending(r=>r.Region.Length).FirstOrDefault()?.Style??Default;
}

public sealed record CreatureVisualSettings(SurfaceNoiseSettings Noise,CreatureMaterialSettings Materials)
{
    public static CreatureVisualSettings Default {get;}=new(SurfaceNoiseSettings.Disabled,CreatureMaterialSettings.Clay);
    public bool IsDefault=>!Noise.Active&&Materials.Default==SurfaceMaterialStyle.Clay&&Materials.Regions.Count==0;
}

public sealed record PreparedCreatureSurface(CreatureGeometry Geometry,
    IReadOnlyDictionary<int,BakedSurfaceSection> Fields,
    CreatureMaterialSettings Materials,float DisplacementScale);

/// <summary>Prepare material attributes in rest coordinates. When geometry
/// uses a cellular field, the emission mask is the same baked sample. A
/// material-only molten surface can still have cracks without displacement.</summary>
public static class CreatureSurfaceMaterials
{
    public static PreparedCreatureSurface Prepare(BakedCreatureSurface baked,CreatureVisualSettings settings)
    {
        ArgumentNullException.ThrowIfNull(baked);ArgumentNullException.ThrowIfNull(settings);
        var result=new Dictionary<int,BakedSurfaceSection>();
        foreach(var section in baked.Geometry.Sections)
        {
            var field=baked.Fields.GetValueOrDefault(section.Index)??new BakedSurfaceSection(
                section.Mesh.Vertices,Array.AsReadOnly(new float[section.Mesh.Vertices.Count]));
            var style=settings.Materials.For(section.Name);
            var hasCellular=baked.Fields.ContainsKey(section.Index)&&settings.Noise.Active&&settings.Noise.Layers.Any(l=>l.Enabled&&l.AmplitudeMetres>0&&
                l.Matches(section.Name)&&l.Field.Algorithm==SurfaceNoiseAlgorithm.Cellular);
            if(style.Kind==CreatureSurfaceMaterial.MoltenRock&&!hasCellular)
            {
                var sampler=new SurfaceNoiseSampler(new(settings.Materials.Seed,SurfaceNoiseAlgorithm.Cellular,style.DetailFrequency,1));
                var cracks=field.RestCoordinates.Select(p=>Math.Clamp(1-(sampler.Sample(p)+1)*6,0,1)).ToArray();
                field=field with {CellularCrackMask=Array.AsReadOnly(cracks)};
            }
            result.Add(section.Index,field);
        }
        return new(baked.Geometry,new System.Collections.ObjectModel.ReadOnlyDictionary<int,BakedSurfaceSection>(result),
            settings.Materials,baked.DisplacementScale);
    }
}
