using MineIT.WorldGeneration.Planet.Definition;
using MineIT.WorldGeneration.Terrain.Features.Catalog;
using MineIT.WorldGeneration.Terrain.Features.Basins;
using MineIT.WorldGeneration.Terrain.Height;
using MineIT.WorldGeneration.Terrain.Hydrology;

namespace MineIT.WorldGeneration.Planet.Calibration;

public static class SeaLevelCalibrator
{
    public static double CalibrateProvisional(
        PlanetDefinition planet,
        SeaLevelCalibrationTuning tuning)
    {
        ArgumentNullException.ThrowIfNull(planet);
        ArgumentNullException.ThrowIfNull(tuning);

        var targetWetFraction = ResolveTargetWetFraction(planet, tuning);
        var heights = SampleMacroHeights(planet, tuning);
        if (heights.Count == 0)
            return 0d;

        if (targetWetFraction <= 0d)
            return ResolveDrySeaLevelMeters(heights);

        return BisectSeaLevelFromHeights(heights, targetWetFraction, tuning.WetFractionTolerance);
    }

    public static double CalibrateFinal(
        PlanetDefinition planet,
        IElevationFeatureCatalog catalog,
        SeaLevelCalibrationTuning tuning)
    {
        ArgumentNullException.ThrowIfNull(planet);
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(tuning);

        var targetWetFraction = ResolveTargetWetFraction(planet, tuning);
        var addresses = StratifiedCubeSphereSampler.Generate(tuning.SamplesPerFace, planet.Terrain.Seed);
        var provisionalSeaLevel = planet.Terrain.Profile.SeaLevelMeters;

        if (targetWetFraction <= 0d)
        {
            var macroHeights = SampleMacroShelfHeights(planet, addresses);
            return macroHeights.Count == 0 ? provisionalSeaLevel : ResolveDrySeaLevelMeters(macroHeights);
        }

        return BisectSeaLevelFromSamples(
            addresses,
            targetWetFraction,
            tuning.WetFractionTolerance,
            provisionalSeaLevel,
            address => EvaluateCalibrationSample(planet, catalog, address),
            (sample, seaLevel) => PlanetLandHeightEvaluator.IsSubmergedForSeaLevelCalibration(
                sample.macroShelfHeight,
                seaLevel,
                sample.basinContribution));
    }

    internal static double ComputeTargetWetFraction(float waterPresence, SeaLevelCalibrationTuning tuning) =>
        ComputeTargetWetFractionFromLiquidAmount(waterPresence * 100f, tuning);

    internal static double ResolveTargetWetFraction(PlanetDefinition planet, SeaLevelCalibrationTuning tuning)
    {
        ArgumentNullException.ThrowIfNull(planet);
        ArgumentNullException.ThrowIfNull(tuning);

        if (!planet.ResolvedFeatureFlags.EnableHeightSeaLevelCalibration)
            return 0d;

        if (!OpenOceanSupportEvaluator.SupportsOpenOcean(planet))
            return 0d;

        var liquidAmount = planet.ArchetypeAttributes.Hydrology.WaterPresence * 100f;
        return ComputeTargetWetFractionFromLiquidAmount(liquidAmount, tuning);
    }

    internal static double MeasureSubmergedFraction(
        PlanetDefinition planet,
        IElevationFeatureCatalog catalog,
        SeaLevelCalibrationTuning tuning,
        double? seaLevelMeters = null)
    {
        ArgumentNullException.ThrowIfNull(planet);
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(tuning);

        var seaLevel = seaLevelMeters ?? planet.Terrain.Profile.SeaLevelMeters;
        var addresses = StratifiedCubeSphereSampler.Generate(tuning.SamplesPerFace, planet.Terrain.Seed);
        if (addresses.Count == 0)
            return 0d;

        var submergedCount = addresses.Count(address =>
        {
            var sample = EvaluateCalibrationSample(planet, catalog, address);
            return PlanetLandHeightEvaluator.IsSubmergedForSeaLevelCalibration(
                sample.macroShelfHeight,
                seaLevel,
                sample.basinContribution);
        });

        return submergedCount / (double)addresses.Count;
    }

    internal static double MeasureMacroSubmergedFraction(
        PlanetDefinition planet,
        SeaLevelCalibrationTuning tuning,
        double? seaLevelMeters = null)
    {
        ArgumentNullException.ThrowIfNull(planet);
        ArgumentNullException.ThrowIfNull(tuning);

        var seaLevel = seaLevelMeters ?? planet.Terrain.Profile.SeaLevelMeters;
        var addresses = StratifiedCubeSphereSampler.Generate(tuning.SamplesPerFace, planet.Terrain.Seed);
        if (addresses.Count == 0)
            return 0d;

        var submergedCount = addresses.Count(address =>
        {
            var unitDirection = CubeSphereProjection.ToUnitSphere(address);
            var macroShelfHeight = TerrainHeightEvaluation.EvaluateMacroShelfHeightMeters(planet, unitDirection);
            return macroShelfHeight < seaLevel;
        });

        return submergedCount / (double)addresses.Count;
    }

    private static (double height, double macroShelfHeight, BasinHeightContributionResult basinContribution) EvaluateCalibrationSample(
        PlanetDefinition planet,
        IElevationFeatureCatalog catalog,
        CubeSphereSurfaceAddress address)
    {
        var unitDirection = CubeSphereProjection.ToUnitSphere(address);
        var macroShelfHeight = TerrainHeightEvaluation.EvaluateMacroShelfHeightMeters(planet, unitDirection);
        var height = PlanetLandHeightEvaluator.EvaluateRules1Through6(planet, catalog, address);
        var local = SurfaceFeatureLocalCoordinatesConverter.FromAddress(address, planet.RadiusMeters);
        var basinContribution = planet.ResolvedFeatureFlags.EnableElevationPlacedBasins
            ? BasinHeightContribution.Evaluate(
                catalog.Basins.GetNearbyBasins(new SurfaceSampleRequest(planet.PlanetId, address)),
                local)
            : default;
        return (height, macroShelfHeight, basinContribution);
    }

    private static List<double> SampleMacroHeights(PlanetDefinition planet, SeaLevelCalibrationTuning tuning)
    {
        var addresses = StratifiedCubeSphereSampler.Generate(tuning.SamplesPerFace, planet.Terrain.Seed);
        return SampleMacroShelfHeights(planet, addresses);
    }

    private static List<double> SampleMacroShelfHeights(
        PlanetDefinition planet,
        IReadOnlyList<CubeSphereSurfaceAddress> addresses)
    {
        var heights = new List<double>(addresses.Count);
        foreach (var address in addresses)
        {
            var unitDirection = CubeSphereProjection.ToUnitSphere(address);
            heights.Add(TerrainHeightEvaluation.EvaluateMacroShelfHeightMeters(planet, unitDirection));
        }

        return heights;
    }

    private static double ResolveDrySeaLevelMeters(IReadOnlyList<double> macroShelfHeightsMeters) =>
        macroShelfHeightsMeters.Min() - 1d;

    private static double ComputeTargetWetFractionFromLiquidAmount(float liquidAmount, SeaLevelCalibrationTuning tuning) =>
        Math.Clamp(liquidAmount * tuning.WetFractionScale, 0f, (float)tuning.MaxWetFraction);

    private static double BisectSeaLevelFromHeights(
        IReadOnlyList<double> heights,
        double targetWetFraction,
        double tolerance)
    {
        var sorted = heights.OrderBy(h => h).ToList();
        var low = Percentile(sorted, targetWetFraction);
        var high = sorted[^1] + 200d;
        var bestSeaLevel = low;
        var bestError = double.MaxValue;

        for (var iteration = 0; iteration < 32; iteration++)
        {
            var mid = (low + high) * 0.5;
            var wetFraction = sorted.Count(h => h < mid) / (double)sorted.Count;
            var error = Math.Abs(wetFraction - targetWetFraction);
            if (error < bestError)
            {
                bestError = error;
                bestSeaLevel = mid;
            }

            if (error <= tolerance)
                return mid;

            if (wetFraction < targetWetFraction)
                low = mid;
            else
                high = mid;
        }

        return bestSeaLevel;
    }

    private static double BisectSeaLevelFromSamples<T>(
        IReadOnlyList<T> samples,
        double targetWetFraction,
        double tolerance,
        double initialSeaLevel,
        Func<T, (double height, double macroShelfHeight, BasinHeightContributionResult basinContribution)> sampleSelector,
        Func<(double height, double macroShelfHeight, BasinHeightContributionResult basinContribution), double, bool> isSubmerged)
    {
        var heights = samples.Select(s => sampleSelector(s).height).OrderBy(h => h).ToList();
        if (heights.Count == 0)
            return initialSeaLevel;

        var low = Math.Min(initialSeaLevel, heights[0]) - 50d;
        var high = heights[^1] + 200d;
        var bestSeaLevel = initialSeaLevel;
        var bestError = double.MaxValue;

        for (var iteration = 0; iteration < 32; iteration++)
        {
            var mid = (low + high) * 0.5;
            var submergedCount = samples.Count(sample => isSubmerged(sampleSelector(sample), mid));
            var wetFraction = submergedCount / (double)samples.Count;
            var error = Math.Abs(wetFraction - targetWetFraction);
            if (error < bestError)
            {
                bestError = error;
                bestSeaLevel = mid;
            }

            if (error <= tolerance)
                return mid;

            if (wetFraction < targetWetFraction)
                low = mid;
            else
                high = mid;
        }

        if (bestError <= tolerance)
            return bestSeaLevel;

        return ScanSeaLevelThresholds(
            samples,
            targetWetFraction,
            tolerance,
            initialSeaLevel,
            heights,
            sampleSelector,
            isSubmerged,
            bestSeaLevel,
            bestError);
    }

    private static double ScanSeaLevelThresholds<T>(
        IReadOnlyList<T> samples,
        double targetWetFraction,
        double tolerance,
        double initialSeaLevel,
        IReadOnlyList<double> sortedHeights,
        Func<T, (double height, double macroShelfHeight, BasinHeightContributionResult basinContribution)> sampleSelector,
        Func<(double height, double macroShelfHeight, BasinHeightContributionResult basinContribution), double, bool> isSubmerged,
        double fallbackSeaLevel,
        double fallbackError)
    {
        var candidates = new HashSet<double>
        {
            initialSeaLevel,
            Percentile(sortedHeights, targetWetFraction),
            sortedHeights[0] - 1d,
            sortedHeights[^1] + 200d,
        };

        foreach (var height in sortedHeights)
            candidates.Add(height);

        var bestSeaLevel = fallbackSeaLevel;
        var bestError = fallbackError;

        foreach (var seaLevel in candidates.OrderBy(c => c))
        {
            var submergedCount = samples.Count(sample => isSubmerged(sampleSelector(sample), seaLevel));
            var wetFraction = submergedCount / (double)samples.Count;
            var error = Math.Abs(wetFraction - targetWetFraction);
            if (error >= bestError)
                continue;

            bestError = error;
            bestSeaLevel = seaLevel;

            if (error <= tolerance)
                return seaLevel;
        }

        return bestSeaLevel;
    }

    private static double Percentile(IReadOnlyList<double> sortedHeights, double fraction)
    {
        if (sortedHeights.Count == 0)
            return 0d;

        var index = (int)Math.Round((sortedHeights.Count - 1) * Math.Clamp(fraction, 0d, 1d));
        return sortedHeights[Math.Clamp(index, 0, sortedHeights.Count - 1)];
    }

    private static double LerpDouble(double min, double max, float t) =>
        min + ((max - min) * Math.Clamp(t, 0f, 1f));
}
