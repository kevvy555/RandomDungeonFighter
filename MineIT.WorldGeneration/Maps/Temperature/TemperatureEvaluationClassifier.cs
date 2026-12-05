namespace MineIT.WorldGeneration.Maps.Temperature;

public static class TemperatureEvaluationClassifier
{
    public static TemperatureEvaluation WithClassifiedBand(
        this TemperatureEvaluation evaluation,
        PlanetClimateEnvelope envelope) =>
        evaluation with
        {
            Band = TemperatureBandClassifier.Classify(evaluation.TemperatureC, envelope),
        };
}
