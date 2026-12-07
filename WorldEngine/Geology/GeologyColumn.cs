using MineIT.WorldGeneration.Coordinates.Geometry;
using MineIT.WorldGeneration.Terrain.Cover;
using MineIT.WorldGeneration.Terrain.Features.Tectonics;
using MineIT.WorldGeneration.Terrain.Geology;

namespace WorldEngine.Geology;

public enum GeologyDepthBand { AboveSurface, Surface, Shallow, Medium, Deep }
public enum GeologicalMaterialKind { Empty, Cover, HostRock }
public enum HostLithology { Sandstone,Limestone,Shale,Mudstone,Basalt,Andesite,Tuff,Granite,Gneiss,Schist,Evaporite,Breccia,Peridotite }
public sealed record GeologicalLayer(string LayerId,string Name,string Material,GeologicalMaterialKind Kind,double TopElevation,double BottomElevation)
{
    public double ThicknessMetres=>TopElevation-BottomElevation;
}
public sealed record GeologicalSample(double ElevationMetres,double OriginalDepthMetres,GeologyDepthBand Band,
    GeologicalMaterialKind Kind,string? LayerId,string? Material,GeologyContext Context);

/// <summary>Original radial geological boundaries, clipped by erosion and cover.
/// Layer ids are horizon/material descriptors, not resource occurrence ids.
/// No mesh, world mutation, discovery, resource reserve or render-frame dependency.</summary>
public sealed class GeologyColumn
{
    public double OriginalSurfaceElevation {get;}
    public double RadiusMetres {get;}
    public double CrustThicknessMetres {get;}
    public GeologyContext Context {get;}
    public GeologyDeformation Deformation {get;}
    public IReadOnlyList<GeologicalLayer> Layers {get;}
    public double MaximumDepthMetres=>RadiusMetres+OriginalSurfaceElevation;

    private GeologyColumn(double radius,double surface,double crust,GeologyContext context,
        GeologyDeformation deformation,List<GeologicalLayer> layers)
    {
        RadiusMetres=radius;OriginalSurfaceElevation=surface;CrustThicknessMetres=crust;
        Context=context;Deformation=deformation;Layers=layers.AsReadOnly();
    }
    public static GeologyDepthBand BandAt(double depth)
    {
        if(!double.IsFinite(depth))throw new ArgumentOutOfRangeException(nameof(depth));
        return depth<0?GeologyDepthBand.AboveSurface:depth==0?GeologyDepthBand.Surface:
            depth<=50?GeologyDepthBand.Shallow:depth<=2000?GeologyDepthBand.Medium:GeologyDepthBand.Deep;
    }
    public GeologicalSample SampleAtDepth(double depth)
    {
        if(!double.IsFinite(depth)||depth>MaximumDepthMetres)throw new ArgumentOutOfRangeException(nameof(depth));
        double elevation=OriginalSurfaceElevation-depth;
        var band=BandAt(depth);
        if(depth<0)return new(elevation,depth,band,GeologicalMaterialKind.Empty,null,null,Context);
        var layer=Layers.FirstOrDefault(l=>elevation<=l.TopElevation&&elevation>l.BottomElevation)
            ??(depth==MaximumDepthMetres?Layers.Last():throw new InvalidOperationException("Geological column has a gap."));
        return new(elevation,depth,band,layer.Kind,layer.LayerId,layer.Material,Context);
    }
    public static GeologyColumn Build(GeologySeed seed,Vector3D direction,double radius,double originalSurface,
        SurfaceCoverProfile cover,GeologyContext context)
    {
        if(!double.IsFinite(radius)||radius<=0||!double.IsFinite(originalSurface)||originalSurface<=-radius||
            direction.LengthSquared()<1e-24)throw new ArgumentOutOfRangeException(nameof(radius));
        var p=direction.Normalize()*radius;
        // Planet radius is the first-cut crust scale proxy. No Earth-only fixed
        // 500 km stack on small bodies. Composition/thermal calibration is later.
        double crust=Math.Min(radius*.15,Math.Clamp(radius*.008,100,45_000));
        var deform=GeologyDeformation.Evaluate(seed,p,radius,context);
        var layers=new List<GeologicalLayer>();
        double top=originalSurface;
        foreach(var item in cover.Layers??Array.Empty<SurfaceCoverLayer>())
        {
            if(!double.IsFinite(item.ThicknessMeters)||item.ThicknessMeters<0)
                throw new InvalidOperationException("Invalid original surface cover.");
            double bottom=Math.Max(-radius,top-item.ThicknessMeters);
            if(bottom<top)layers.Add(new(seed.Identity("cover:"+item.MaterialId,layers.Count),"Surface cover",
                item.MaterialId,GeologicalMaterialKind.Cover,top,bottom));
            top=bottom;
        }
        // Positive cumulative increments preserve horizon ordering under
        // coherent thickness changes. Absolute radial datum does NOT follow
        // the current terrain surface; eroded layers simply do not appear.
        double[] fractions=[.003,.017,.06,.20,.37,.35];
        string[] names=["Upper bedrock","Shallow strata","Upper crust strata","Middle crust","Crystalline crust","Lower crust"];
        double depth=0;
        for(int i=0;i<fractions.Length&&top>-radius;i++)
        {
            depth+=crust*fractions[i]*(.8+.4*seed.Noise("thickness:"+i,p,Math.Clamp(radius*.025,100,25_000)));
            double horizon=Math.Clamp(deform.TotalMetres-depth,-radius,radius);
            double bottom=Math.Min(top,horizon);
            if(bottom==top)continue;
            var rock=Rock(seed,p,radius,context,i);
            layers.Add(new(seed.Identity("horizon:"+rock,i),names[i],rock.ToString(),GeologicalMaterialKind.HostRock,top,bottom));
            top=bottom;
        }
        if(top>-radius)layers.Add(new(seed.Identity("mantle-context",0),"Deep interior context",HostLithology.Peridotite.ToString(),
            GeologicalMaterialKind.HostRock,top,-radius));
        return new(radius,originalSurface,crust,context,deform,layers);
    }
    private static HostLithology Rock(GeologySeed seed,Vector3D p,double radius,GeologyContext context,int index)
    {
        HostLithology[] choices;
        if(index>=4)choices=context.Crust==PlateCrustType.Oceanic?
            [HostLithology.Basalt,HostLithology.Peridotite]:[HostLithology.Granite,HostLithology.Gneiss,HostLithology.Schist];
        else if(index>=2)choices=context.Magmatism>.35||context.Crust==PlateCrustType.Oceanic?
            [HostLithology.Basalt,HostLithology.Andesite,HostLithology.Granite]:
            [HostLithology.Granite,HostLithology.Gneiss,HostLithology.Schist];
        else choices=context.SurfaceProvince switch
        {
            GeologyProvince.SedimentaryBasin or GeologyProvince.OldSeabed or GeologyProvince.CarbonBasin=>
                [HostLithology.Sandstone,HostLithology.Limestone,HostLithology.Shale,HostLithology.Mudstone],
            GeologyProvince.SaltRichProvince=>[HostLithology.Evaporite,HostLithology.Shale,HostLithology.Limestone],
            GeologyProvince.VolcanicProvince or GeologyProvince.HydrothermalProvince=>[HostLithology.Basalt,HostLithology.Andesite,HostLithology.Tuff],
            GeologyProvince.FaultZone or GeologyProvince.ImpactProvince=>[HostLithology.Breccia,HostLithology.Granite,HostLithology.Schist],
            GeologyProvince.AncientCrust or GeologyProvince.MetalRichProvince=>[HostLithology.Granite,HostLithology.Gneiss,HostLithology.Schist],
            GeologyProvince.SilicaRichProvince=>[HostLithology.Sandstone,HostLithology.Granite],
            _=>context.Crust==PlateCrustType.Oceanic?[HostLithology.Basalt,HostLithology.Tuff]:
                [HostLithology.Sandstone,HostLithology.Granite,HostLithology.Shale]
        };
        var roll=seed.Noise("lithology:"+index,p,Math.Clamp(radius*.04,200,50_000));
        return choices[Math.Min(choices.Length-1,(int)(roll*choices.Length))];
    }
}
