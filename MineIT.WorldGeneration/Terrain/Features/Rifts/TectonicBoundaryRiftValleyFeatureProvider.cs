using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Terrain.Features.Shared;

namespace MineIT.WorldGeneration.Terrain.Features.Rifts;

public sealed class TectonicBoundaryRiftValleyFeatureProvider : IRiftValleyFeatureProvider
{
    private readonly TectonicRiftRegionLookup _lookup;

    public TectonicBoundaryRiftValleyFeatureProvider(PlanetDefinition planet)
    {
        var features = TectonicBoundaryRiftValleyGenerator.Build(planet);
        var regionGrid = new SurfaceFeatureRegionGrid(
            planet.Terrain.Profile.MountainFeatureRegionSizeMeters,
            planet.RadiusMeters);
        _lookup = new TectonicRiftRegionLookup(planet, regionGrid, features);
    }

    public IReadOnlyList<RiftValleyFeature> GetNearbyRiftValleys(SurfaceSampleRequest request) =>
        _lookup.GetNearbyRiftValleys(request);

    public IReadOnlyList<RiftValleyFeature> GetAllRiftValleys() => _lookup.GetAllRiftValleys();
}
