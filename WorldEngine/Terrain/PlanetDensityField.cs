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
        var sample=sampler.Sample(new SurfaceSampleRequest(planet.PlanetId,address with {ElevationMeters=0},false));
        return address.ElevationMeters-sample.HeightMeters;
    }

    public double Sample(MetricPosition position,TerrainEditSnapshot edits) => edits.Apply(position,BaseDensity(position));
}
