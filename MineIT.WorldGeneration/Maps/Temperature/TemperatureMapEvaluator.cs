
using MineIT.WorldGeneration.Planet.Profiles.Tuning;

namespace MineIT.WorldGeneration.Maps.Temperature;

public sealed class TemperatureMapEvaluator
{
    private const double RegionalNoiseAmplitudeC = 20d;
    private const double VolcanicNoiseAmplitudeC = 80d;
    private const double RegionalTemperatureWavelengthMeters = 5_000_000d;
    private const double VolcanicTemperatureWavelengthMeters = 1_500_000d;
    private const int RegionalTemperatureSeedOffset = 10_000;
    private const int VolcanicTemperatureSeedOffset = 20_000;

    public TemperatureEvaluation Evaluate(TemperatureSampleRequest request)
    {
        var profile = request.Profile;
        var direction = request.Direction.Normalize();
        var temperature = profile.Temperature;
        var geology = profile.Geology;

        var maxPoleCoolingC =
            PlanetTemperatureTuning.MaxPoleCoolingC
            * request.BranchTuning.MaxPoleCoolingScale;

        var latitude01 = Math.Abs(direction.Y);
        var latitudeModifier =
            -latitude01
            * maxPoleCoolingC
            * temperature.LatitudeTemperatureStrength;

        var elevationModifier = TemperatureElevationLapse.ComputeElevationModifier(
            request.ClimateElevationMeters,
            temperature.ElevationCoolingStrength);

        var regionalNoise = SampleRegionalNoise(direction, request);
        var regionalNoiseModifier =
            regionalNoise
            * RegionalNoiseAmplitudeC
            * temperature.RegionalTemperatureNoise
            * temperature.TemperatureVariation;

        var volcanicNoise = SampleVolcanicNoise(direction, request);
        var volcanicModifier =
            Math.Max(0d, volcanicNoise)
            * VolcanicNoiseAmplitudeC
            * geology.Volcanism;
        volcanicModifier = Math.Clamp(volcanicModifier, 0d, 120d);

        var temperatureC =
            temperature.BaseTemperatureC
            + temperature.AtmosphereGreenhouseDeltaC
            + latitudeModifier
            + elevationModifier
            + regionalNoiseModifier
            + volcanicModifier;

        return new TemperatureEvaluation(
            temperatureC,
            latitudeModifier,
            elevationModifier,
            regionalNoiseModifier,
            volcanicModifier,
            TemperatureBand.Mild);
    }

    private static double SampleRegionalNoise(
        Vector3D direction,
        TemperatureSampleRequest request)
    {
        return TerrainNoiseSampler.SampleFractalNoise(
            direction,
            request.PlanetRadiusMeters,
            RegionalTemperatureWavelengthMeters,
            octaves: 3,
            persistence: 0.55,
            lacunarity: 2.0,
            request.Seed + RegionalTemperatureSeedOffset);
    }

    private static double SampleVolcanicNoise(
        Vector3D direction,
        TemperatureSampleRequest request)
    {
        return TerrainNoiseSampler.SampleFractalNoise(
            direction,
            request.PlanetRadiusMeters,
            VolcanicTemperatureWavelengthMeters,
            octaves: 3,
            persistence: 0.55,
            lacunarity: 2.0,
            request.Seed + VolcanicTemperatureSeedOffset);
    }
}
