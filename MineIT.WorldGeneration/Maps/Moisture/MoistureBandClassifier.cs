namespace MineIT.WorldGeneration.Maps.Moisture;

public static class MoistureBandClassifier
{
    private const double AridMax = 0.15;
    private const double DryMax = 0.35;
    private const double ModerateMax = 0.60;
    private const double WetMax = 0.85;

    public static MoistureBand Classify(double moisture)
    {
        if (moisture < AridMax)
            return MoistureBand.Arid;
        if (moisture < DryMax)
            return MoistureBand.Dry;
        if (moisture < ModerateMax)
            return MoistureBand.Moderate;
        if (moisture < WetMax)
            return MoistureBand.Wet;

        return MoistureBand.Saturated;
    }
}
