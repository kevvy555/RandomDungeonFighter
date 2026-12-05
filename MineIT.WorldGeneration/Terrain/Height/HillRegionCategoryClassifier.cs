using MineIT.WorldGeneration.Planet.Definition;

namespace MineIT.WorldGeneration.Terrain.Height;

public static class HillRegionCategoryClassifier
{
    private const double SubduedNormMax = 0.30d;
    private const double BaselineNormMax = 0.55d;
    private const double ElevatedNormMax = 0.72d;

    public static HillRegionCategory Classify(PlanetDefinition planet, Vector3D unitDirection)
    {
        ArgumentNullException.ThrowIfNull(planet);

        var profile = planet.Terrain.Profile;
        var macroShelfMeters = TerrainHeightEvaluation.EvaluateMacroShelfHeightMeters(planet, unitDirection);
        var hillRegion = HillRegionGainEvaluation.Resolve(planet, unitDirection, macroShelfMeters);

        return Classify(
            hillRegion.ProvinceNorm,
            macroShelfMeters,
            profile.SeaLevelMeters,
            planet.ResolvedFeatureFlags.EnableHeightHillRegions);
    }

    /// <summary>
    /// Bands use pre-coastal province norm (0..1 from region noise), not coast-modified gain.
    /// Coastal falloff still softens fractal gain near shore but must not collapse the diagnostic map.
    /// </summary>
    internal static HillRegionCategory Classify(
        double provinceNorm,
        double macroShelfMeters,
        double seaLevelMeters,
        bool hillRegionsEnabled)
    {
        if (macroShelfMeters < seaLevelMeters)
            return HillRegionCategory.Excluded;

        if (!hillRegionsEnabled)
            return HillRegionCategory.Neutral;

        var norm = Math.Clamp(provinceNorm, 0d, 1d);

        if (norm < SubduedNormMax)
            return HillRegionCategory.Subdued;

        if (norm < BaselineNormMax)
            return HillRegionCategory.Baseline;

        if (norm < ElevatedNormMax)
            return HillRegionCategory.Elevated;

        return HillRegionCategory.HillCountry;
    }
}
