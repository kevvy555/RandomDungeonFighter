using MineIT.WorldGeneration.Content;
using MineIT.WorldGeneration.Planet.Archetypes;
using MineIT.WorldGeneration.Planet.Definition;
using MineIT.WorldGeneration.Planet.Profiles;
using MineIT.WorldGeneration.Generation;
using MineIT.WorldGeneration.Planet.Types;
using MineIT.WorldGeneration.Seeds;
using MineIT.WorldGeneration.Sky;
using MineIT.WorldGeneration.Terrain.Features.Catalog;
using MineIT.WorldGeneration.Terrain.Features.Tectonics;

namespace MineIT.WorldGeneration.Planet.Definition;

public static class PlanetDefinitionFactory
{
    public static PlanetDefinition CreateFromArchetype(
        string planetId,
        string displayName,
        double radiusMeters,
        int universeSeed,
        PlanetArchetypeAttributes attributes,
        PlanetTerrainProfile? terrainProfileOverride = null,
        int? generatorVersion = null,
        TerrainGenerationFeatureFlags? featureFlags = null,
        PlanetTypeCentroids? centroids = null,
        PlanetType? primaryTypeOverride = null)
    {
        ArgumentNullException.ThrowIfNull(attributes);

        var planetSeed = SeedDerivation.DerivePlanetSeed(universeSeed, planetId);
        var radiusKm = radiusMeters / 1000d;
        var classification = PlanetTypeClassifier.Classify(
            attributes,
            centroids ?? new PlanetTypeCentroids(),
            radiusKm,
            planetSeed);
        var atmosphereType = AtmosphereTypeClassifier.Classify(attributes);
        var primaryType = primaryTypeOverride ?? classification.PrimaryType;
        var generationProfile = PlanetGenerationProfileBuilder.Build(attributes, primaryType);
        var resolvedFeatureFlags = (featureFlags ?? TerrainGenerationFeatureFlags.Default)
            .WithDependenciesEnforced();
        var terrainProfile = BodySizeScaling.ApplyRockyPlanet(
            (terrainProfileOverride
                    ?? PlanetTerrainProfileMapper.Map(
                        generationProfile,
                        attributes.Physics.GravityG,
                        attributes.Atmosphere.TectonicActivity))
                .WithFeatureFlagsApplied(resolvedFeatureFlags),
            radiusKm);
        var terrainSeed = SeedDerivation.DeriveSubSeed(planetSeed, "terrain");
        var skySeed = SeedDerivation.DeriveSubSeed(planetSeed, "sky");
        var version = generatorVersion ?? GenerationVersion.Current;

        return new PlanetDefinition(
            planetId,
            displayName,
            radiusMeters,
            planetSeed,
            version,
            primaryType,
            atmosphereType,
            attributes,
            generationProfile,
            new PlanetTerrainDefinition(terrainSeed, version, terrainProfile),
            PlanetSkyGenerator.Generate(skySeed),
            TectonicPlateLayout.Empty,
            ElevationFeatureCatalogs.Empty,
            FeatureFlags: resolvedFeatureFlags).WithMacroClimateMaps(samplesPerFace: 0);
    }

    public static PlanetDefinition RebuildFromSnapshot(
        string planetId,
        string displayName,
        double radiusMeters,
        int planetSeed,
        int terrainSeed,
        int terrainGeneratorVersion,
        int skySeed,
        string terrainProfileId,
        string planetTypeId,
        PlanetArchetypeAttributes attributes,
        AtmosphereType atmosphereType = AtmosphereType.Thin,
        TerrainGenerationFeatureFlags? featureFlags = null)
    {
        ArgumentNullException.ThrowIfNull(attributes);

        var planetType = PlanetTypeCatalog.FromId(planetTypeId);
        var generationProfile = PlanetGenerationProfileBuilder.Build(attributes, planetType);
        var profile = PlanetTerrainProfileRegistry.IsKnownProfileId(terrainProfileId)
            ? PlanetTerrainProfileRegistry.ResolveProfile(terrainProfileId)
            : BodySizeScaling.ApplyRockyPlanet(
                PlanetTerrainProfileMapper.Map(
                    generationProfile,
                    attributes.Physics.GravityG,
                    attributes.Atmosphere.TectonicActivity),
                radiusMeters / 1000d);
        var resolvedSkySeed = skySeed != 0
            ? skySeed
            : SeedDerivation.DeriveSubSeed(planetSeed, "sky");
        var resolvedFeatureFlags = (featureFlags ?? TerrainGenerationFeatureFlags.Default)
            .WithDependenciesEnforced();

        return new PlanetDefinition(
            planetId,
            displayName,
            radiusMeters,
            planetSeed,
            terrainGeneratorVersion,
            planetType,
            atmosphereType,
            attributes,
            generationProfile,
            new PlanetTerrainDefinition(terrainSeed, terrainGeneratorVersion, profile),
            PlanetSkyGenerator.Generate(resolvedSkySeed),
            TectonicPlateLayout.Empty,
            ElevationFeatureCatalogs.Empty,
            FeatureFlags: resolvedFeatureFlags).WithMacroClimateMaps(samplesPerFace: 0);
    }
}
