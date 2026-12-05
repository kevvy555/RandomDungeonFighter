using MineIT.WorldGeneration.Content;
using MineIT.WorldGeneration.Planet.Archetypes;
using MineIT.WorldGeneration.Planet.Derived;
using MineIT.WorldGeneration.Seeds;

namespace MineIT.WorldGeneration.Planet.Types;

internal static class PlanetTypeCentroidMatcher
{
    internal const double DefaultMatchThreshold = 0.42d;

    private static readonly (string Key, double Weight)[] WeightedDimensions =
    [
        ("LiquidAmount", 1.2d),
        ("PhotosyntheticCoverage", 1.0d),
        ("Volcanism", 1.1d),
        ("SulphurAbundance", 0.8d),
        ("CarbonAbundance", 0.9d),
        ("MetalRichness", 0.7d),
        ("SaltRichness", 0.6d),
        ("BaseTemperatureC", 0.9d),
        ("TectonicActivity", 0.8d),
        ("MoistureLevel", 1.0d),
        ("ToxicityPotential", 0.7d),
        ("AtmosphericDensity", 0.70d),
        ("RadioactivePotential", 0.55d),
        ("PlanetSize", 0.45d),
        ("CrustComplexity", 0.55d),
    ];

    internal static PlanetType Match(
        PlanetArchetypeAttributes attributes,
        PlanetTypeCentroids centroids,
        double radiusKm,
        int planetSeed,
        double matchThreshold = DefaultMatchThreshold)
    {
        ArgumentNullException.ThrowIfNull(attributes);
        ArgumentNullException.ThrowIfNull(centroids);

        var rollVector = BuildRollVector(attributes, radiusKm);
        var distances = new Dictionary<PlanetType, double>();

        foreach (var (planetTypeName, centroidAttributes) in centroids.CentroidsByPlanetType)
        {
            if (!TryParsePlanetType(planetTypeName, out var planetType))
                continue;

            distances[planetType] = ComputeWeightedL1Distance(rollVector, centroidAttributes);
        }

        if (distances.Count == 0)
            return PlanetType.StandardRockyPlanet;

        var minDistance = distances.Values.Min();
        var candidates = distances
            .Where(pair => Math.Abs(pair.Value - minDistance) <= 1e-9)
            .Select(pair => pair.Key)
            .ToList();

        PlanetType best;
        if (candidates.Count == 1)
        {
            best = candidates[0];
        }
        else
        {
            var tieSeed = SeedDerivation.DeriveSubSeed(planetSeed, "planet-type-tie");
            var tieRandom = new Random(tieSeed);
            best = candidates[tieRandom.Next(candidates.Count)];
        }

        if (minDistance > matchThreshold)
            return PlanetType.StandardRockyPlanet;

        return best;
    }

    internal static IReadOnlyDictionary<PlanetType, double> ComputeDistances(
        PlanetArchetypeAttributes attributes,
        PlanetTypeCentroids centroids,
        double radiusKm)
    {
        var rollVector = BuildRollVector(attributes, radiusKm);
        var distances = new Dictionary<PlanetType, double>();

        foreach (var (planetTypeName, centroidAttributes) in centroids.CentroidsByPlanetType)
        {
            if (!TryParsePlanetType(planetTypeName, out var planetType))
                continue;

            distances[planetType] = ComputeWeightedL1Distance(rollVector, centroidAttributes);
        }

        return distances;
    }

    private static Dictionary<string, double> BuildRollVector(
        PlanetArchetypeAttributes attributes,
        double radiusKm)
    {
        var radiusKmValue = radiusKm / 1000d;
        var planetSizeNorm = Math.Clamp((radiusKmValue - 500d) / 11500d, 0d, 1d);
        var tempNorm = Math.Clamp((attributes.Climate.BareBaseTemperatureC + 80f) / 480f, 0f, 1f);
        var photosyntheticCoverage = attributes.Climate.ThermalClass == PlanetThermalClass.Temperate
            ? attributes.Biology.PhotosyntheticCoverage
            : 0f;

        return new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase)
        {
            ["LiquidAmount"] = attributes.Hydrology.WaterPresence,
            ["PhotosyntheticCoverage"] = photosyntheticCoverage,
            ["Volcanism"] = attributes.Geology.Volcanism,
            ["SulphurAbundance"] = attributes.Chemistry.SulphurRichness,
            ["CarbonAbundance"] = attributes.Chemistry.CarbonRichness,
            ["MetalRichness"] = attributes.Geology.MetalRichness,
            ["SaltRichness"] = attributes.Chemistry.SaltRichness,
            ["BaseTemperatureC"] = tempNorm,
            ["TectonicActivity"] = attributes.Atmosphere.TectonicActivity,
            ["MoistureLevel"] = attributes.Hydrology.MoistureLevel,
            ["ToxicityPotential"] = attributes.Chemistry.ToxicityPotential,
            ["AtmosphericDensity"] = attributes.Atmosphere.AtmosphericDensity,
            ["RadioactivePotential"] = attributes.Geology.RadioactivePotential,
            ["PlanetSize"] = planetSizeNorm,
            ["CrustComplexity"] = attributes.Geology.CrustComplexity,
        };
    }

    private static double ComputeWeightedL1Distance(
        IReadOnlyDictionary<string, double> rollVector,
        IReadOnlyDictionary<string, double> centroidAttributes)
    {
        double distance = 0d;
        foreach (var (key, weight) in WeightedDimensions)
        {
            if (!rollVector.TryGetValue(key, out var rollValue))
                continue;

            if (!centroidAttributes.TryGetValue(key, out var centroidValue))
                centroidValue = rollValue;

            distance += weight * Math.Abs(rollValue - centroidValue);
        }

        return distance;
    }

    private static bool TryParsePlanetType(string planetTypeName, out PlanetType planetType) =>
        Enum.TryParse(planetTypeName, ignoreCase: true, out planetType);
}
