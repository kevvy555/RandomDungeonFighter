using MineIT.WorldGeneration.Planet.Profiles;
using MineIT.WorldGeneration.Planet.Calibration;
using MineIT.WorldGeneration.Terrain.Features.Basins;
using MineIT.WorldGeneration.Terrain.Features.Mountains;
using MineIT.WorldGeneration.Terrain.Features.Rifts;
using MineIT.WorldGeneration.Terrain.Features.Shared;
using MineIT.WorldGeneration.Terrain.Features.Tectonics;

namespace MineIT.WorldGeneration.Terrain.Features.Catalog;

/// <summary>
/// Sole wiring site for Stage 2a elevation feature providers.
/// </summary>
/// <remarks>
/// <para>
/// Construction uses a temporary bootstrap mountain provider so
/// <see cref="TerrainFeaturePlacementField"/> can classify dry-land cells while the
/// primary mountain provider (which depends on the placement field) is being wired.
/// </para>
/// <para>
/// Order: bootstrapMountains → placementField → mountainRanges → basins.
/// </para>
/// </remarks>
public static class ElevationFeatureCatalogBuilder
{
    public static IElevationFeatureCatalog Build(PlanetDefinition planet)
    {
        ArgumentNullException.ThrowIfNull(planet);

        var flags = planet.ResolvedFeatureFlags;
        if (!flags.RequiresPlacedElevationCatalog)
            return EmptyElevationFeatureCatalog.Instance;

        var bootstrapMountains = new DeterministicMountainRangeFeatureProvider(planet);
        var placementField = new TerrainFeaturePlacementField(planet, bootstrapMountains);
        IMountainRangeFeatureProvider mountainRanges = flags.EnableElevationPlacedMountains
            ? CreateMountainProvider(planet, placementField)
            : EmptyMountainRangeFeatureProvider.Instance;
        IRiftValleyFeatureProvider riftValleys = flags.EnableElevationPlacedMountains
            ? CreateRiftProvider(planet)
            : EmptyRiftValleyFeatureProvider.Instance;
        IBasinFeatureProvider basins = flags.EnableElevationPlacedBasins
            ? new DeterministicBasinFeatureProvider(planet, mountainRanges, placementField)
            : EmptyBasinFeatureProvider.Instance;

        return new DeterministicElevationFeatureCatalog(mountainRanges, riftValleys, basins);
    }

    private static IRiftValleyFeatureProvider CreateRiftProvider(PlanetDefinition planet)
    {
        if (planet.TectonicLayout.PlateCount >= 2 && planet.TectonicLayout.BoundaryArcs.Count > 0)
            return new TectonicBoundaryRiftValleyFeatureProvider(planet);

        return EmptyRiftValleyFeatureProvider.Instance;
    }

    private static IMountainRangeFeatureProvider CreateMountainProvider(
        PlanetDefinition planet,
        TerrainFeaturePlacementField placementField)
    {
        if (planet.TectonicLayout.PlateCount >= 2 && planet.TectonicLayout.Boundaries.Count > 0)
            return new TectonicBoundaryMountainFeatureProvider(planet, placementField);

        return new DeterministicMountainRangeFeatureProvider(planet, placementField);
    }

    public static IElevationFeatureCatalog BuildAndWarmGlobally(
        PlanetDefinition planet,
        int calibrationSamplesPerFace = 750)
    {
        var catalog = Build(planet);
        if (ReferenceEquals(catalog, EmptyElevationFeatureCatalog.Instance))
            return catalog;

        WarmForCalibrationSamples(planet, catalog, calibrationSamplesPerFace);
        return catalog;
    }

    private static void WarmForCalibrationSamples(
        PlanetDefinition planet,
        IElevationFeatureCatalog catalog,
        int samplesPerFace)
    {
        var addresses = StratifiedCubeSphereSampler.Generate(samplesPerFace, planet.Terrain.Seed);
        var margin = Math.Max(
            planet.Terrain.Profile.MountainFeatureRegionSizeMeters,
            planet.Terrain.Profile.WaterbodyFeatureRegionSizeMeters);

        foreach (var address in addresses)
        {
            var local = SurfaceFeatureLocalCoordinatesConverter.FromAddress(address, planet.RadiusMeters);
            catalog.WarmRegionsForLocalBounds(
                local.Face,
                local.LocalXMeters - margin,
                local.LocalXMeters + margin,
                local.LocalZMeters - margin,
                local.LocalZMeters + margin);
        }
    }
}
