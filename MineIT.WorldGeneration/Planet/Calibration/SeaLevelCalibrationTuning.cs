namespace MineIT.WorldGeneration.Planet.Calibration;

public sealed record SeaLevelCalibrationTuning
{
    /// <summary>Liquid amount is 0–100; scale 0.01 maps e.g. 46% inventory → 46% submerged macro surface.</summary>
    public double WetFractionScale { get; init; } = 0.01;

    public double MaxWetFraction { get; init; } = 0.95;

    public double FlatVariationThreshold { get; init; } = 15d;

    public double FlatDryOffsetMeters { get; init; } = -40d;

    public double FlatFloodedOffsetMeters { get; init; } = 120d;

    public double WetFractionTolerance { get; init; } = 0.10;

    public int SamplesPerFace { get; init; } = 750;

    public static SeaLevelCalibrationTuning Default { get; } = new();
}
