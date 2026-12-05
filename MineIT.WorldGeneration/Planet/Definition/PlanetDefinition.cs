using MineIT.WorldGeneration.Maps.Coastal;
using MineIT.WorldGeneration.Maps.Moisture;
using MineIT.WorldGeneration.Maps.Temperature;
using MineIT.WorldGeneration.Planet.Profiles;
using MineIT.WorldGeneration.Sky;
using MineIT.WorldGeneration.Terrain.Biomes;
using MineIT.WorldGeneration.Terrain.Features.Catalog;
using MineIT.WorldGeneration.Terrain.Features.Tectonics;

namespace MineIT.WorldGeneration.Planet.Definition;

public sealed record PlanetDefinition(
    string PlanetId,
    string DisplayName,
    double RadiusMeters,
    int PlanetSeed,
    int GenerationVersion,
    PlanetType PlanetType,
    AtmosphereType AtmosphereType,
    PlanetArchetypeAttributes ArchetypeAttributes,
    PlanetGenerationProfile GenerationProfile,
    PlanetTerrainDefinition Terrain,
    SkyDefinition Sky,
    TectonicPlateLayout TectonicLayout,
    IElevationFeatureCatalog ElevationCatalog,
    SurfaceBiomeCalibratedThresholds? CalibratedBiomeThresholds = null,
    TerrainGenerationFeatureFlags? FeatureFlags = null,
    CoastalBandMap CoastalBandMap = null!,
    DistanceBandMap DistanceBandMap = null!,
    PlanetClimateEnvelope ClimateEnvelope = null!,
    MoistureZoneMap MoistureZoneMap = null!)
{
    public PlanetClimateEnvelope ResolvedClimateEnvelope =>
        ClimateEnvelope ?? throw new InvalidOperationException("Planet climate envelope has not been baked.");

    public MoistureZoneMap ResolvedMoistureZoneMap =>
        MoistureZoneMap ?? throw new InvalidOperationException("Planet moisture zone map has not been baked.");
    public CoastalBandMap ResolvedCoastalBandMap => CoastalBandMap ?? CoastalBandMap.Empty;

    public DistanceBandMap ResolvedDistanceBandMap => DistanceBandMap ?? DistanceBandMap.Empty;

    public TerrainGenerationFeatureFlags ResolvedFeatureFlags =>
        FeatureFlags ?? TerrainGenerationFeatureFlags.Default;
}
