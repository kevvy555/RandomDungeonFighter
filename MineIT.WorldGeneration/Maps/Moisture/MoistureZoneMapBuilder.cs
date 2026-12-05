using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Coordinates.Geometry;
using MineIT.WorldGeneration.Maps.Coastal;
using MineIT.WorldGeneration.Maps.Temperature;
using MineIT.WorldGeneration.Planet.Definition;
using MineIT.WorldGeneration.Planet.Profiles;
using MineIT.WorldGeneration.Planet.Profiles.Tuning;
using MineIT.WorldGeneration.Terrain.Hydrology;

namespace MineIT.WorldGeneration.Maps.Moisture;

public static class MoistureZoneMapBuilder
{
    private const double RainfallNoiseWavelengthMeters = 5_000_000d;
    private const int RainfallSeedOffset = 30_000;
    private const double OceanMacroMoisture01 = 1.0d;

    /// <summary>Coast proximity share of macro moisture (rest comes from rainfall − evaporation).</summary>
    private const double CoastTermWeight = 0.55d;

    /// <summary>Boost so inland rainfall provinces read clearly against coast decay.</summary>
    private const double RainfallTermWeight = 0.90d;

    /// <summary>Near-coast evaporation floor so temperature matters away from pure shoreline.</summary>
    private const double EvaporationInlandBlendMin = 0.40d;

    private static readonly TemperatureMapEvaluator TemperatureEvaluator = new();

    public static MoistureZoneMap Build(PlanetDefinition planet, int samplesPerFace)
    {
        ArgumentNullException.ThrowIfNull(planet);
        _ = samplesPerFace;

        var cellsPerEdge = CoastalBandMapTuning.GridCellsPerFaceEdge;
        var faceUvExtent = CoastalBandMapTuning.FaceUvExtent;
        var moistureProfile = planet.GenerationProfile.Moisture;
        var branchTuning = PlanetMoistureZoneTuning.ForPlanetType(planet.PlanetType);
        var useCoastProximity =
            planet.ResolvedFeatureFlags.EnableOceanOpenWater
            && OpenOceanSupportEvaluator.SupportsOpenOcean(planet);

        ShorelineDistanceFields? distanceFields = useCoastProximity
            ? ShorelineDistanceFieldBuilder.Build(planet, cellsPerEdge, faceUvExtent)
            : null;

        var totalCells = 6 * cellsPerEdge * cellsPerEdge;
        var evaluations = new MoistureZoneEvaluation[totalCells];
        var inlandFloor = Math.Clamp(moistureProfile.MoistureLevel * branchTuning.InlandFloorScale, 0d, 1d);
        var coastPeak = Math.Clamp(
            branchTuning.CoastPeakMoisture01 * (0.75d + (moistureProfile.WaterPresence * 0.25d)),
            inlandFloor,
            1d);
        var decayKm = ComputeDecayKilometers(branchTuning, moistureProfile);
        var climateElevationMeters = planet.Terrain.Profile.SeaLevelMeters;
        var branchTemperatureTuning = PlanetTemperatureTuning.ForPlanetType(planet.PlanetType);

        for (var index = 0; index < totalCells; index++)
        {
            Vector3D direction;
            double shoreDistanceKm;
            var isOcean = false;

            if (distanceFields is not null)
            {
                var mask = distanceFields.Mask;
                direction = mask.CellCenterDirections[index];
                isOcean = mask.IsOcean[index];
                shoreDistanceKm = isOcean
                    ? SanitizeDistance(distanceFields.OceanDistanceKilometers[index])
                    : SanitizeDistance(distanceFields.LandDistanceKilometers[index]);
            }
            else
            {
                direction = ResolveUniformDirection(index, cellsPerEdge);
                shoreDistanceKm = decayKm;
            }

            if (isOcean)
            {
                evaluations[index] = new MoistureZoneEvaluation(
                    OceanMacroMoisture01,
                    shoreDistanceKm,
                    Rainfall01: 1.0d,
                    Evaporation01: 0d);
                continue;
            }

            var inland01 = Smoothstep(0d, decayKm, shoreDistanceKm);
            var coastTerm = Lerp(coastPeak, inlandFloor, inland01) * CoastTermWeight;
            var rainfall01 = SampleRainfallNoise(direction, planet) * moistureProfile.RainfallStrength;
            var macroTemperature = TemperatureEvaluator.Evaluate(new TemperatureSampleRequest(
                direction,
                climateElevationMeters,
                planet.RadiusMeters,
                planet.GenerationProfile,
                planet.Terrain.Seed,
                branchTemperatureTuning)).TemperatureC;
            var heat01 = InverseLerp(0d, 100d, macroTemperature);
            var evaporationBlend = EvaporationInlandBlendMin + ((1d - EvaporationInlandBlendMin) * inland01);
            var evaporation01 = heat01 * moistureProfile.EvaporationStrength * evaporationBlend;
            var macroMoisture = Math.Clamp(
                coastTerm + (rainfall01 * RainfallTermWeight) - evaporation01,
                0d,
                1d);

            evaluations[index] = new MoistureZoneEvaluation(
                macroMoisture,
                shoreDistanceKm,
                rainfall01,
                evaporation01);
        }

        return MoistureZoneMap.FromGrid(new MoistureZoneGrid(cellsPerEdge, faceUvExtent, evaluations));
    }

    private static double ComputeDecayKilometers(
        PlanetMoistureZoneBranchTuning branchTuning,
        MoistureGenerationProfile moistureProfile)
    {
        var rainfallScale = 0.75d + (moistureProfile.RainfallStrength * 0.75d);
        var evaporationScale = 1.1d - (moistureProfile.EvaporationStrength * 0.45d);
        return branchTuning.CoastDecayKilometers * rainfallScale * evaporationScale;
    }

    private static double SampleRainfallNoise(Vector3D direction, PlanetDefinition planet)
    {
        var noise = TerrainNoiseSampler.SampleFractalNoise(
            direction,
            planet.RadiusMeters,
            RainfallNoiseWavelengthMeters,
            octaves: 3,
            persistence: 0.55,
            lacunarity: 2.0,
            planet.Terrain.Seed + RainfallSeedOffset);

        return Math.Max(0d, (noise + 1d) * 0.5d);
    }

    private static Vector3D ResolveUniformDirection(int index, int cellsPerEdge)
    {
        var cellsPerFace = cellsPerEdge * cellsPerEdge;
        var faceIndex = index / cellsPerFace;
        var faceOffset = index % cellsPerFace;
        var row = faceOffset / cellsPerEdge;
        var col = faceOffset % cellsPerEdge;
        var face = (CubeSphereFaceId)faceIndex;
        var extent = CoastalBandMapTuning.FaceUvExtent;
        var u = (((col + 0.5d) / cellsPerEdge) * 2d * extent) - extent;
        var v = (((row + 0.5d) / cellsPerEdge) * 2d * extent) - extent;
        return CubeSphereProjection.ToUnitSphere(new CubeSphereSurfaceAddress(face, u, v, 0d));
    }

    private static double SanitizeDistance(double distanceKm) =>
        double.IsPositiveInfinity(distanceKm) ? 0d : distanceKm;

    private static double Smoothstep(double edge0, double edge1, double value)
    {
        var t = InverseLerp(edge0, edge1, value);
        return t * t * (3d - (2d * t));
    }

    private static double InverseLerp(double min, double max, double value)
    {
        if (max <= min)
            return 0d;

        return Math.Clamp((value - min) / (max - min), 0d, 1d);
    }

    private static double Lerp(double from, double to, double t) =>
        from + ((to - from) * t);
}
