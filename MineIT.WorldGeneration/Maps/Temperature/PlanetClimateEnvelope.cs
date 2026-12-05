namespace MineIT.WorldGeneration.Maps.Temperature;

public sealed record PlanetClimateEnvelope(
    double ReferenceEquatorTemperatureC,
    double ReferencePoleTemperatureC,
    double ReferenceMinTemperatureC,
    double ReferenceMaxTemperatureC,
    double[] BandThresholdsC)
{
    public static readonly TemperatureBand[] RelativeBands =
    [
        TemperatureBand.PolarCold,
        TemperatureBand.Cold,
        TemperatureBand.Cool,
        TemperatureBand.Mild,
        TemperatureBand.Warm,
        TemperatureBand.Hot,
        TemperatureBand.Searing,
    ];
}
