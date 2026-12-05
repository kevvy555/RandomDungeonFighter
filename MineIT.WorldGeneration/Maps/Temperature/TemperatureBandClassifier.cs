namespace MineIT.WorldGeneration.Maps.Temperature;

public static class TemperatureBandClassifier
{
    private const double CryogenicThresholdC = -120d;
    private const double DeepFrozenThresholdC = -60d;
    private const double ExtremeHotThresholdC = 200d;
    private const double MoltenThresholdC = 450d;

    public static TemperatureBand Classify(double temperatureC, PlanetClimateEnvelope envelope)
    {
        ArgumentNullException.ThrowIfNull(envelope);

        if (temperatureC < CryogenicThresholdC)
            return TemperatureBand.Cryogenic;
        if (temperatureC < DeepFrozenThresholdC)
            return TemperatureBand.DeepFrozen;
        if (temperatureC >= MoltenThresholdC)
            return TemperatureBand.Molten;
        if (temperatureC >= ExtremeHotThresholdC)
            return TemperatureBand.ExtremeHot;

        return ClassifyRelative(temperatureC, envelope);
    }

    private static TemperatureBand ClassifyRelative(double temperatureC, PlanetClimateEnvelope envelope)
    {
        var thresholds = envelope.BandThresholdsC;
        if (thresholds.Length != PlanetClimateEnvelope.RelativeBands.Length - 1)
            throw new InvalidOperationException("Climate envelope band thresholds are invalid.");

        for (var index = 0; index < thresholds.Length; index++)
        {
            if (temperatureC < thresholds[index])
                return PlanetClimateEnvelope.RelativeBands[index];
        }

        return PlanetClimateEnvelope.RelativeBands[^1];
    }

    public static bool IsFrozenBand(TemperatureBand band) =>
        TemperatureBandMapper.IsFrozenBand(band);
}
