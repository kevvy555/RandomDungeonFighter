using MineIT.WorldGeneration.Coordinates.Geometry;
using MineIT.WorldGeneration.Planet.Definition;
using MineIT.WorldGeneration.Planet.Profiles.Tuning;

namespace MineIT.WorldGeneration.Maps.Temperature;

public static class PlanetClimateEnvelopeBuilder
{
    private static readonly TemperatureMapEvaluator Evaluator = new();

    public static PlanetClimateEnvelope Build(PlanetDefinition planet)
    {
        ArgumentNullException.ThrowIfNull(planet);

        var branchTuning = PlanetTemperatureTuning.ForPlanetType(planet.PlanetType);
        var equator = Evaluate(planet, new Vector3D(1d, 0d, 0d), 0d, branchTuning);
        var pole = Evaluate(planet, new Vector3D(0d, 1d, 0d), 0d, branchTuning);

        var minTemperatureC = Math.Min(equator, pole);
        var maxTemperatureC = Math.Max(equator, pole);

        for (var index = 0; index < 16; index++)
        {
            var direction = SampleDirection(index);
            var equatorDirection = new Vector3D(direction.X, 0d, direction.Z);
            if (equatorDirection.LengthSquared() > 1e-12d)
            {
                var equatorSample = Evaluate(planet, equatorDirection.Normalize(), 0d, branchTuning);
                maxTemperatureC = Math.Max(maxTemperatureC, equatorSample);
            }

            var poleSample = Evaluate(planet, direction.Normalize(), 0d, branchTuning);
            var mountainSample = Evaluate(planet, direction.Normalize(), 4_000d, branchTuning);
            minTemperatureC = Math.Min(minTemperatureC, Math.Min(poleSample, mountainSample));
        }

        var poleReference = Math.Min(equator, pole);
        var equatorReference = Math.Max(equator, pole);
        if (Math.Abs(equatorReference - poleReference) < 1d)
            equatorReference = poleReference + 1d;

        var bandThresholds = BuildRelativeThresholds(poleReference, equatorReference);

        return new PlanetClimateEnvelope(
            equatorReference,
            poleReference,
            minTemperatureC,
            maxTemperatureC,
            bandThresholds);
    }

    private static double[] BuildRelativeThresholds(double poleReferenceC, double equatorReferenceC)
    {
        var span = equatorReferenceC - poleReferenceC;
        var thresholds = new double[PlanetClimateEnvelope.RelativeBands.Length - 1];
        for (var index = 0; index < thresholds.Length; index++)
        {
            var fraction = (index + 1d) / PlanetClimateEnvelope.RelativeBands.Length;
            thresholds[index] = poleReferenceC + (span * fraction);
        }

        return thresholds;
    }

    private static double Evaluate(
        PlanetDefinition planet,
        Vector3D direction,
        double climateElevationMeters,
        PlanetTemperatureBranchTuning branchTuning)
    {
        var evaluation = Evaluator.Evaluate(new TemperatureSampleRequest(
            direction,
            climateElevationMeters,
            planet.RadiusMeters,
            planet.GenerationProfile,
            planet.Terrain.Seed,
            branchTuning));

        return evaluation.TemperatureC;
    }

    private static Vector3D SampleDirection(int index)
    {
        var t = index + 1;
        return new Vector3D(
            Math.Sin(t * 0.71d),
            Math.Cos(t * 0.53d),
            Math.Sin(t * 0.37d));
    }
}
