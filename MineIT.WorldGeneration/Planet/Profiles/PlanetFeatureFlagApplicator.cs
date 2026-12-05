using MineIT.WorldGeneration.Planet.Calibration;
using MineIT.WorldGeneration.Planet.Definition;
using MineIT.WorldGeneration.Terrain.Biomes;
using MineIT.WorldGeneration.Terrain.Features.Catalog;
using MineIT.WorldGeneration.Terrain.Features.Tectonics;

namespace MineIT.WorldGeneration.Planet.Profiles;

/// <summary>
/// Re-applies terrain generation feature flags to an existing planet, mirroring
/// the post-profile stages of <see cref="Create.PlanetCreatePipeline"/>.
/// </summary>
public static class PlanetFeatureFlagApplicator
{
    public static PlanetDefinition Apply(
        PlanetDefinition planet,
        TerrainGenerationFeatureFlags requestedFlags,
        SeaLevelCalibrationTuning seaLevelTuning)
    {
        ArgumentNullException.ThrowIfNull(planet);
        ArgumentNullException.ThrowIfNull(seaLevelTuning);

        var featureFlags = requestedFlags.WithDependenciesEnforced();
        var radiusKm = planet.RadiusMeters / 1000d;
        var terrainProfile = BodySizeScaling.ApplyRockyPlanet(
            PlanetTerrainProfileMapper.Map(
                    planet.GenerationProfile,
                    planet.ArchetypeAttributes.Physics.GravityG,
                    planet.ArchetypeAttributes.Atmosphere.TectonicActivity)
                .WithFeatureFlagsApplied(featureFlags),
            radiusKm);

        var updatedPlanet = planet with
        {
            Terrain = planet.Terrain with { Profile = terrainProfile },
            TectonicLayout = TectonicPlateLayout.Empty,
            ElevationCatalog = ElevationFeatureCatalogs.Empty,
            CalibratedBiomeThresholds = null,
            FeatureFlags = featureFlags,
        };

        var macroSeaLevel = SeaLevelCalibrator.CalibrateProvisional(updatedPlanet, seaLevelTuning);
        updatedPlanet = WithSeaLevelMeters(updatedPlanet, macroSeaLevel);

        var tectonicLayout = featureFlags.EnableOceanTectonicLayout
            ? TectonicPlateLayoutBuilder.Build(updatedPlanet)
            : TectonicPlateLayout.Empty;
        updatedPlanet = updatedPlanet with { TectonicLayout = tectonicLayout };

        updatedPlanet = updatedPlanet.WithMacroClimateMaps(seaLevelTuning.SamplesPerFace);

        var elevationCatalog = ElevationFeatureCatalogBuilder.BuildAndWarmGlobally(
            updatedPlanet,
            seaLevelTuning.SamplesPerFace);
        updatedPlanet = updatedPlanet with { ElevationCatalog = elevationCatalog };

        SurfaceBiomeCalibratedThresholds? calibratedBiomeThresholds = null;
        if (featureFlags.EnableSurfaceBiomeCalibration && featureFlags.EnableSurfaceLandformBiomes)
            calibratedBiomeThresholds = SurfaceBiomeThresholdCalibrator.Calibrate(updatedPlanet, elevationCatalog);

        return updatedPlanet with { CalibratedBiomeThresholds = calibratedBiomeThresholds };
    }

    private static PlanetDefinition WithSeaLevelMeters(PlanetDefinition planet, double seaLevelMeters) =>
        planet with
        {
            Terrain = planet.Terrain with
            {
                Profile = planet.Terrain.Profile with { SeaLevelMeters = seaLevelMeters },
            },
        };
}
