using MineIT.WorldGeneration.Maps.Moisture;
using MineIT.WorldGeneration.Maps.Temperature;
using MineIT.WorldGeneration.Planet.Profiles.Tuning;
using MineIT.WorldGeneration.Terrain.Coastal;

namespace MineIT.WorldGeneration.Terrain.Sampling;

public sealed class FlatSurfaceProvider : IPlanetSurfaceSampler
{
    private static readonly SurfaceDebugValues NeutralDebug = new(
        ContinentalMask: 0d,
        MountainMask: 0d,
        MountainRidge: 0d,
        BasinMask: 0d,
        RollingHillNoise: 0d,
        LocalHillNoise: 0d,
        RoughnessNoise: 0d,
        TemperatureC: 0d,
        TemperatureBand: TemperatureBand.Mild,
        LatitudeTemperatureModifier: 0d,
        ElevationTemperatureModifier: 0d,
        RegionalTemperatureModifier: 0d,
        VolcanicTemperatureModifier: 0d,
        Moisture: 0d,
        WaterPresence: 0d,
        MoistureBand: MoistureBand.Moderate,
        BasinMoistureContribution: 0d,
        RainfallMoistureContribution: 0d,
        EvaporationMoisturePenalty: 0d,
        TemperatureMoisturePenalty: 0d,
        IceCoverage: 0d);

    private readonly PlanetDefinition _planet;
    private readonly TemperatureMapEvaluator _temperatureEvaluator = new();
    private readonly MoistureMapEvaluator _moistureEvaluator = new();

    public FlatSurfaceProvider(PlanetDefinition planet)
    {
        _planet = planet;
    }

    public SurfaceSample Sample(SurfaceSampleRequest request)
    {
        if (!string.Equals(request.PlanetId, _planet.PlanetId, StringComparison.Ordinal))
            throw new ArgumentException($"Request planet '{request.PlanetId}' does not match provider planet '{_planet.PlanetId}'.", nameof(request));

        var waterLevel = _planet.Terrain.Profile.SeaLevelMeters;
        var unitDirection = CubeSphereProjection.ToUnitSphere(request.Address);
        var temperature = _temperatureEvaluator
            .Evaluate(new TemperatureSampleRequest(
                unitDirection,
                0d,
                _planet.RadiusMeters,
                _planet.GenerationProfile,
                _planet.Terrain.Seed,
                PlanetTemperatureTuning.ForPlanetType(_planet.PlanetType)))
            .WithClassifiedBand(_planet.ResolvedClimateEnvelope);
        var macroMoisture = MoistureZoneMapSampler.Sample(_planet, unitDirection).MacroMoisture01;
        var moisture = _moistureEvaluator.Evaluate(new MoistureSampleRequest(
            unitDirection,
            0d,
            waterLevel,
            Math.Max(0d, waterLevel),
            0d,
            0d,
            SurfaceWaterBodyKind.None,
            SurfaceLiquidKind.None,
            temperature.TemperatureC,
            temperature.Band,
            _planet.RadiusMeters,
            _planet.GenerationProfile,
            _planet.Terrain.Seed,
            macroMoisture));
        var debug = NeutralDebug with
        {
            TemperatureC = temperature.TemperatureC,
            TemperatureBand = temperature.Band,
            LatitudeTemperatureModifier = temperature.LatitudeModifier,
            ElevationTemperatureModifier = temperature.ElevationModifier,
            RegionalTemperatureModifier = temperature.RegionalNoiseModifier,
            VolcanicTemperatureModifier = temperature.VolcanicModifier,
            Moisture = moisture.Moisture,
            WaterPresence = moisture.WaterPresence,
            MoistureBand = moisture.Band,
            BasinMoistureContribution = moisture.BasinContribution,
            RainfallMoistureContribution = moisture.RainfallContribution,
            EvaporationMoisturePenalty = moisture.EvaporationPenalty,
            TemperatureMoisturePenalty = moisture.TemperaturePenalty,
            IceCoverage = moisture.IceCoverage,
        };

        return new SurfaceSample(
            HeightMeters: 0d,
            WaterLevelMeters: waterLevel,
            WaterDepthMeters: Math.Max(0d, waterLevel),
            Slope: 0d,
            Landform: SurfaceLandform.Plains,
            Biome: SurfaceBiome.None,
            Material: SurfaceMaterial.Soil,
            DebugValues: debug,
            LandformBlendWeights: SurfaceLandformBlendWeights.PlainsOnly,
            NormalizedElevation: 0d,
            BasinStrength: 0d,
            IsBelowSeaLevel: 0d < waterLevel,
            IsBasin: false,
            CoastalRealm: CoastalRealm.Inland,
            CoastalBand: CoastalBand.None,
            WaterBodyKind: SurfaceWaterBodyKind.None,
            WaterbodyType: SurfaceWaterbodyType.None,
            LiquidKind: SurfaceLiquidKind.None,
            LiquidPhase: SurfaceLiquidPhase.None,
            TemperatureC: temperature.TemperatureC,
            TemperatureBand: temperature.Band,
            RegionalTemperatureC: temperature.TemperatureC,
            RegionalTemperatureBand: temperature.Band,
            Moisture: moisture.Moisture,
            WaterPresence: moisture.WaterPresence,
            MoistureBand: moisture.Band,
            ClimateBiomeAffinities: SurfaceClimateBiomeAffinities.None,
            ClimateBiomeBlendWeights: SurfaceClimateBiomeBlendWeights.None);
    }
}
