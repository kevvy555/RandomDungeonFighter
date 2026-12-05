namespace MineIT.WorldGeneration.Planet.Profiles;

internal static partial class TerrainTuning
{
    public const double HillRegionWavelengthMeters = 80_000d;
    public const int HillRegionNoiseOctaves = 2;

    // Multi-octave gradient fBm compresses toward zero; dividing by this spread restores 0..1 field range.
    public const double HillFieldNoiseSpread = 0.42d;

    public const double HillRegionGainMin = 0.35d;
    public const double HillRegionGainMax = 3.0d;
    public const double HillRegionGainMinFloor = 0.35d;
    public const double HillRegionGainMaxCeiling = 3.0d;
}
