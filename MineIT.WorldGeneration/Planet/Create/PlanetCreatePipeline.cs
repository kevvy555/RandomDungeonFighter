using MineIT.WorldGeneration.Generation;
using MineIT.WorldGeneration.Planet.Archetypes;
using MineIT.WorldGeneration.Planet.Calibration;
using MineIT.WorldGeneration.Planet.Definition;
using MineIT.WorldGeneration.Planet.Profiles;
using MineIT.WorldGeneration.Planet.Types;
using MineIT.WorldGeneration.Seeds;
using MineIT.WorldGeneration.Sky;
using MineIT.WorldGeneration.Terrain.Biomes;
using MineIT.WorldGeneration.Terrain.Features.Catalog;
using MineIT.WorldGeneration.Terrain.Features.Tectonics;

namespace MineIT.WorldGeneration.Planet.Create;

public static class PlanetCreatePipeline
{
    public static PlanetDefinition Create(PlanetCreateContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var header = context.ArchetypeScenario?.Header ?? context.Header;
        var system = context.ArchetypeScenario?.System ?? context.System;

        var archetypeContext = new PlanetArchetypeGenerationContext(
            header,
            system,
            context.Generation,
            context.Tuning.DerivedChains);
        var attributes = context.ArchetypeAttributesOverride
            ?? ProceduralArchetypeGenerator.Generate(
                archetypeContext,
                header.PlanetSeed,
                ResolvePreDerivedOverrides(context),
                ResolvePostDerivedOverrides(context));
        var radiusKm = context.RadiusMeters / 1000d;
        var classification = PlanetTypeClassifier.Classify(
            attributes,
            context.Generation.PlanetTypeCentroids,
            radiusKm,
            header.PlanetSeed);
        var primaryType = context.PrimaryTypeOverride ?? classification.PrimaryType;
        var atmosphereType = AtmosphereTypeClassifier.Classify(attributes);
        var generationProfile = PlanetGenerationProfileBuilder.Build(attributes, primaryType);
        var featureFlags = context.Tuning.FeatureFlags.WithDependenciesEnforced();
        var mappedProfile = context.TerrainProfileOverride
            ?? PlanetTerrainProfileMapper.Map(
                generationProfile,
                attributes.Physics.GravityG,
                attributes.Atmosphere.TectonicActivity);
        mappedProfile = PlanetTypeShowcaseTerrainProfiles.Apply(primaryType, mappedProfile);
        var terrainProfile = BodySizeScaling.ApplyRockyPlanet(
            mappedProfile.WithFeatureFlagsApplied(featureFlags),
            radiusKm);
        var terrainSeed = SeedDerivation.DeriveSubSeed(header.PlanetSeed, "terrain");
        var skySeed = SeedDerivation.DeriveSubSeed(header.PlanetSeed, "sky");

        var planet = new PlanetDefinition(
            header.PlanetId,
            context.DisplayName,
            context.RadiusMeters,
            header.PlanetSeed,
            GenerationVersion.Current,
            primaryType,
            atmosphereType,
            attributes,
            generationProfile,
            new PlanetTerrainDefinition(terrainSeed, GenerationVersion.Current, terrainProfile),
            PlanetSkyGenerator.Generate(skySeed),
            TectonicPlateLayout.Empty,
            ElevationFeatureCatalogs.Empty,
            CalibratedBiomeThresholds: null,
            FeatureFlags: featureFlags);

        var seaLevelTuning = context.Tuning.SeaLevelCalibration;

        var macroSeaLevel = SeaLevelCalibrator.CalibrateProvisional(planet, seaLevelTuning);
        planet = WithSeaLevelMeters(planet, macroSeaLevel);

        var tectonicLayout = featureFlags.EnableOceanTectonicLayout
            ? TectonicPlateLayoutBuilder.Build(planet)
            : TectonicPlateLayout.Empty;
        planet = planet with { TectonicLayout = tectonicLayout };

        planet = planet.WithMacroClimateMaps(seaLevelTuning.SamplesPerFace);

        var elevationCatalog = ElevationFeatureCatalogBuilder.BuildAndWarmGlobally(
            planet,
            seaLevelTuning.SamplesPerFace);
        planet = planet with { ElevationCatalog = elevationCatalog };

        SurfaceBiomeCalibratedThresholds? calibratedBiomeThresholds = null;
        if (featureFlags.EnableSurfaceBiomeCalibration && featureFlags.EnableSurfaceLandformBiomes)
            calibratedBiomeThresholds = SurfaceBiomeThresholdCalibrator.Calibrate(planet, elevationCatalog);

        return planet with { CalibratedBiomeThresholds = calibratedBiomeThresholds };
    }

    private static ArchetypePreDerivedOverrides? ResolvePreDerivedOverrides(PlanetCreateContext context)
    {
        var scenarioDefaults = context.ArchetypeScenario?.DefaultOverrides;
        var uiOverrides = context.ArchetypePreDerivedOverrides;

        if (scenarioDefaults is null)
            return uiOverrides;

        return uiOverrides is null ? scenarioDefaults : scenarioDefaults.Merge(uiOverrides);
    }

    private static ArchetypePostDerivedOverrides? ResolvePostDerivedOverrides(PlanetCreateContext context) =>
        context.ArchetypePostDerivedOverrides;

    private static PlanetDefinition WithSeaLevelMeters(PlanetDefinition planet, double seaLevelMeters) =>
        planet with
        {
            Terrain = planet.Terrain with
            {
                Profile = planet.Terrain.Profile with { SeaLevelMeters = seaLevelMeters },
            },
        };
}
