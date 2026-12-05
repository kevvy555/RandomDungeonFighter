using MineIT.WorldGeneration.Planet.Definition;
using MineIT.WorldGeneration.Terrain.Sampling;
using WorldEngine.Spatial;

namespace WorldEngine.Terrain;

/// <summary>Negative solid, positive air. A radial height-derived density, not an exact Euclidean SDF.</summary>
public sealed class PlanetDensityField(PlanetDefinition planet, IPlanetSurfaceSampler sampler)
{
    public double BaseDensity(MetricPosition position)
    {
        if(position.FrameId!=planet.PlanetId) throw new ArgumentException("Wrong planetary frame.");
        var metres=position.ToMetres();
        if(metres.LengthSquared()<=1e-24) return -planet.RadiusMeters;
        var address=PlanetCoordinates.ToSurface(position,planet.RadiusMeters);
        var request=new SurfaceSampleRequest(planet.PlanetId,address with {ElevationMeters=0},false,false);
        var height=sampler is ProceduralSurfaceProvider procedural?procedural.SampleHeight(request):sampler.Sample(request).HeightMeters;
        return address.ElevationMeters-height;
    }

    public double Sample(MetricPosition position,TerrainEditSnapshot edits) => edits.Apply(position,BaseDensity(position));
}
