using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Planet.Definition;
using MineIT.WorldGeneration.Terrain.Sampling;
using WorldEngine.Spatial;

namespace WorldEngine.Geology;

/// <summary>On-demand pristine geological truth. Never called by ordinary
/// surface rendering; caller owns discovery, current occupancy and depletion.</summary>
public sealed class PlanetGeologySampler(PlanetDefinition planet,IPlanetSurfaceSampler surface)
{
    public GeologySeed Seed {get;}=new(planet.PlanetSeed,planet.PlanetId,planet.GenerationVersion);
    public GeologyColumn Column(MetricPosition position)
    {
        if(position.FrameId!=planet.PlanetId)throw new ArgumentException("Wrong planetary frame.");
        var direction=position.ToMetres().Normalize();
        if(direction.LengthSquared()<1e-24)throw new ArgumentException("Planet centre has no column direction.");
        // Canonical cube-face tie break is shared with PlanetCoordinates.
        var address=CubeSphereProjection.FromUnitSphere(direction);
        var sample=surface.Sample(new SurfaceSampleRequest(planet.PlanetId,address));
        var context=GeologyContext.Resolve(planet.TectonicLayout,direction,planet.RadiusMeters,sample.GeologyProvince);
        return GeologyColumn.Build(Seed,direction,planet.RadiusMeters,sample.HeightMeters,sample.SurfaceCoverProfile,context);
    }
    public GeologicalSample Sample(MetricPosition position)
    {
        var column=Column(position);
        var elevation=position.ToMetres().Length()-planet.RadiusMeters;
        return column.SampleAtDepth(column.OriginalSurfaceElevation-elevation);
    }
}
