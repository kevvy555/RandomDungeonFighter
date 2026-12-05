using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Planet.Definition;
using MineIT.WorldGeneration.Terrain.Biomes;
using MineIT.WorldGeneration.Terrain.Deposits;
using MineIT.WorldGeneration.Terrain.Geology;
using MineIT.WorldGeneration.Terrain.Sampling;
using WorldEngine.Spatial;

namespace WorldEngine.Terrain;

public sealed record OriginalGeologySample(double OriginalDepthMetres,SurfaceMaterial OriginalSurfaceMaterial,
    GeologyProvince Province,string? ShallowCategory,string? OccurrenceId)
{
    // No speculative deep-rock catalogue or grade calculation in Cut 1.
    public string HostDescription=>OriginalDepthMetres<0?"Above original ground":
        ShallowCategory??(OriginalDepthMetres==0?OriginalSurfaceMaterial.ToString():"Unclassified host rock");
}

/// <summary>Diagnostic query of the imported original surface and shallow geological bodies.
/// Does not change composition when excavation removes material and does not create reserves.</summary>
public static class OriginalGeologyProbe
{
    public static OriginalGeologySample Sample(PlanetDefinition planet,IPlanetSurfaceSampler sampler,MetricPosition position)
    {
        if(position.FrameId!=planet.PlanetId)throw new ArgumentException("Wrong planet frame.");
        var address=PlanetCoordinates.ToSurface(position,planet.RadiusMeters);
        var ground=sampler.Sample(new SurfaceSampleRequest(planet.PlanetId,address with {ElevationMeters=0}));
        double depth=ground.HeightMeters-address.ElevationMeters;
        var addressing=new CubeSphereChunkAddressing(planet.RadiusMeters,QuarryGeologySampler.CellSizeMeters);
        foreach(var cell in addressing.EnumerateWindow(address,1).OrderBy(c=>c.FaceId).ThenBy(c=>c.X).ThenBy(c=>c.Y))
        {
            var centre=addressing.GetChunkCenterAddress(cell);
            foreach(var body in QuarryGeologySampler.Query(planet,sampler,centre).OrderBy(b=>b.OccurrenceId,StringComparer.Ordinal))
            {
                if(!body.IsShallow||body.ThicknessMeters<=0)continue;
                var original=sampler.Sample(new SurfaceSampleRequest(planet.PlanetId,body.Center));
                var frame=new LocalPlanetFrame(planet.PlanetId,planet.RadiusMeters,
                    body.Center with {ElevationMeters=original.HeightMeters});
                var local=frame.ToLocal(position);
                var half=body.ThicknessMeters/2;
                var y=(local.Y+body.SignedTopDepthMeters+half)/half;
                if((local.X*local.X+local.Z*local.Z)/(body.RadiusMeters*body.RadiusMeters)+y*y<=1)
                    return new(depth,ground.Material,body.Province,body.CategoryId,body.OccurrenceId);
            }
        }
        return new(depth,ground.Material,ground.GeologyProvince,null,null);
    }
}
