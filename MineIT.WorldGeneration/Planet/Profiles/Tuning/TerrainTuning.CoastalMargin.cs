namespace MineIT.WorldGeneration.Planet.Profiles;

internal static partial class TerrainTuning
{
    /// <summary>Land-side hill region gain falloff band from macro coastline (meters above sea on macro shelf).</summary>
    public const double CoastalHillFalloffMaxMeters = 8_000d;

    /// <summary>Minimum hill region gain multiplier at the macro coastline on land.</summary>
    public const double CoastalHillFalloffMinGain = 0.35d;

    /// <summary>Horizontal band from macro coast where talus erosion shapes cliff faces.</summary>
    public const double CoastalErosionBandMeters = 2_000d;

    /// <summary>Maximum talus carve depth on cliff lower faces near the coast.</summary>
    public const double CoastalTalusMaxCarveMeters = 28d;

    /// <summary>Extra irregularity multiplier applied on placed basin rim bands.</summary>
    public const double BasinRimIrregularityBoost = 1.8d;
}
