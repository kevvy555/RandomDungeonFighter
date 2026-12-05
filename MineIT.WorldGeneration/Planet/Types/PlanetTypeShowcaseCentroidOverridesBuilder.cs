using MineIT.WorldGeneration.Content;
using MineIT.WorldGeneration.Planet.Archetypes;

namespace MineIT.WorldGeneration.Planet.Types;

internal static class PlanetTypeShowcaseCentroidOverridesBuilder
{
    internal static ArchetypePostDerivedOverrides BuildPostDerivedOverrides(
        PlanetType planetType,
        GenerationContentCatalog generation)
    {
        ArgumentNullException.ThrowIfNull(generation);

        var centroid = ResolveCentroid(planetType, generation.PlanetTypeCentroids);
        var tuning = PlanetTypeShowcaseTuning.For(planetType);
        return new ArchetypePostDerivedOverrides
        {
            TectonicActivity = ScaleCentroid(centroid, "TectonicActivity", tuning.TectonicActivityDelta, fallback: 35f),
        };
    }

    internal static ArchetypePreDerivedOverrides Build(
        PlanetType planetType,
        GenerationContentCatalog generation)
    {
        ArgumentNullException.ThrowIfNull(generation);

        var centroid = ResolveCentroid(planetType, generation.PlanetTypeCentroids);
        var tuning = PlanetTypeShowcaseTuning.For(planetType);

        return new ArchetypePreDerivedOverrides
        {
            LiquidAmount = ScaleCentroid(centroid, "LiquidAmount", tuning.LiquidAmountDelta),
            Volcanism = ScaleCentroid(centroid, "Volcanism", tuning.VolcanismDelta),
            BiosphereVigor = ScaleCentroid(centroid, "PhotosyntheticCoverage", tuning.BiosphereVigorDelta),
            SulphurAbundance = ScaleCentroid(centroid, "SulphurAbundance", tuning.SulphurAbundanceDelta),
            CarbonAbundance = ScaleCentroid(centroid, "CarbonAbundance", tuning.CarbonAbundanceDelta),
            MetalRichness = ScaleCentroid(centroid, "MetalRichness", tuning.MetalRichnessDelta),
            AtmosphericDensity = ScaleCentroid(centroid, "AtmosphericDensity", tuning.AtmosphericDensityDelta),
            InternalHeatPotential = BlendCentroid(
                centroid,
                ("Volcanism", 0.65f),
                ("BaseTemperatureC", 0.35f),
                tuning.InternalHeatPotentialDelta),
            BaseHeightBias = ScaleCentroid(centroid, "CrustComplexity", tuning.BaseHeightBiasDelta),
            BasinStrength = ScaleCentroid(centroid, "MoistureLevel", tuning.BasinStrengthDelta, fallback: 82f),
            ContinentalHeightVariation = ScaleCentroid(
                centroid,
                "CrustComplexity",
                tuning.ContinentalHeightVariationDelta,
                fallback: 40f),
            TerrainRoughness = ScaleCentroid(centroid, "CrustComplexity", tuning.TerrainRoughnessDelta, fallback: 40f),
            LandmassCoherence = ScaleCentroid(centroid, "LiquidAmount", tuning.LandmassCoherenceDelta, fallback: 50f),
            DensityGcm3 = tuning.DensityGcm3 ?? ResolveDensityGcm3(centroid),
        };
    }

    internal static double ResolveRadiusKm(PlanetType planetType, GenerationContentCatalog generation)
    {
        var centroid = ResolveCentroid(planetType, generation.PlanetTypeCentroids);
        var planetSizeNorm = centroid.TryGetValue("PlanetSize", out var size) ? size : 0.45d;
        return 500d + (planetSizeNorm * 11_500d);
    }

    private static float ResolveDensityGcm3(IReadOnlyDictionary<string, double> centroid)
    {
        var planetSizeNorm = centroid.TryGetValue("PlanetSize", out var size) ? size : 0.45d;
        return (float)(4.0d + (planetSizeNorm * 4.5d));
    }

    private static IReadOnlyDictionary<string, double> ResolveCentroid(
        PlanetType planetType,
        PlanetTypeCentroids centroids)
    {
        if (centroids.CentroidsByPlanetType.TryGetValue(planetType.ToString(), out var centroid)
            && centroid is not null)
        {
            return centroid;
        }

        foreach (var (planetTypeName, centroidAttributes) in centroids.CentroidsByPlanetType)
        {
            if (string.Equals(planetTypeName, planetType.ToString(), StringComparison.OrdinalIgnoreCase)
                && centroidAttributes is not null)
            {
                return centroidAttributes;
            }
        }

        throw new InvalidOperationException($"Missing centroid data for planet type '{planetType}'.");
    }

    private static float ScaleCentroid(
        IReadOnlyDictionary<string, double> centroid,
        string key,
        float delta,
        float fallback = 50f)
    {
        var normalized = centroid.TryGetValue(key, out var value) ? value : fallback / 100f;
        return (float)Math.Clamp((normalized * 100d) + delta, 0d, 100d);
    }

    private static float BlendCentroid(
        IReadOnlyDictionary<string, double> centroid,
        (string Key, float Weight) first,
        (string Key, float Weight) second,
        float delta)
    {
        var firstValue = centroid.TryGetValue(first.Key, out var firstNorm) ? firstNorm : 0.5d;
        var secondValue = centroid.TryGetValue(second.Key, out var secondNorm) ? secondNorm : 0.5d;
        var blended = (firstValue * first.Weight) + (secondValue * second.Weight);
        return (float)Math.Clamp((blended * 100d) + delta, 0d, 100d);
    }
}
