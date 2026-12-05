using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Coordinates.Geometry;
using MineIT.WorldGeneration.Planet.Profiles;
using MineIT.WorldGeneration.Terrain.Features.Shared;
using MineIT.WorldGeneration.Terrain.Features.Tectonics;

namespace MineIT.WorldGeneration.Terrain.Features.Mountains;

/// <summary>
/// Places boundary-walk and hotspot mountain ranges from Stage 2a.0 layout.
/// Grid fallback is disabled when a tectonic layout with boundaries is present.
/// </summary>
public sealed class TectonicBoundaryMountainFeatureProvider : IMountainRangeFeatureProvider
{
    private readonly DeterministicMountainRangeFeatureProvider _gridProvider;
    private readonly TectonicMountainRegionLookup? _tectonicLookup;
    private readonly bool _useGridFallback;

    public TectonicBoundaryMountainFeatureProvider(
        PlanetDefinition planet,
        TerrainFeaturePlacementField? placementField)
    {
        _gridProvider = new DeterministicMountainRangeFeatureProvider(planet, placementField);
        _useGridFallback = planet.TectonicLayout.PlateCount < 2 || planet.TectonicLayout.Boundaries.Count == 0;
        if (_useGridFallback)
            return;

        var tectonicFeatures = TectonicBoundaryMountainGenerator.Build(planet);
        var regionGrid = new SurfaceFeatureRegionGrid(
            planet.Terrain.Profile.MountainFeatureRegionSizeMeters,
            planet.RadiusMeters);
        _tectonicLookup = new TectonicMountainRegionLookup(planet, regionGrid, tectonicFeatures);
    }

    public IReadOnlyList<MountainRangeFeature> GetNearbyMountainRanges(SurfaceSampleRequest request) =>
        _useGridFallback
            ? _gridProvider.GetNearbyMountainRanges(request)
            : _tectonicLookup!.GetNearbyMountainRanges(request);

    public IReadOnlyList<MountainRangeFeature> GetAllMountainRanges() =>
        _useGridFallback
            ? _gridProvider.GetAllMountainRanges()
            : _tectonicLookup!.GetAllMountainRanges();

    internal void WarmRegionsForLocalBounds(
        CubeSphereFaceId face,
        double minLocalX,
        double maxLocalX,
        double minLocalZ,
        double maxLocalZ) =>
        _gridProvider.WarmRegionsForLocalBounds(face, minLocalX, maxLocalX, minLocalZ, maxLocalZ);
}
