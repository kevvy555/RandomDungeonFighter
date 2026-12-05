namespace MineIT.WorldGeneration.Planet.Profiles;

internal static partial class TerrainTuning
{
    // Fine carpet on billow slopes — keep as texture, not spike height.
    // (Extreme 400/1200 @ strength 1 caused the needle look at walking scale.)
    public const double HillCountryMicroRoughnessWavelengthMeters = 16_000d;
    public const double HillCountryMicroWavelengthSmoothMeters = 70d;
    public const double HillCountryMicroWavelengthCraggyMeters = 28d;
    public const double HillCountryMicroAmplitudeSmoothMeters = 8d;
    public const double HillCountryMicroAmplitudeMaxMeters = 40d;
    public const double HillCountryMicroFineStrength = 0.45d;
    public const double HillCountryMicroMaskBumpStart = 0.12d;
    public const int HillCountryMicroSmoothNoiseOctaves = 2;
    public const double HillCountryMicroSmoothNoisePersistence = 0.38d;
    public const int HillCountryMicroCraggyNoiseOctaves = 3;
    public const double HillCountryMicroCraggyNoisePersistence = 0.5d;

    // Worley outcrops — modest lumps, not multi-hundred-metre spikes.
    public const double HillCountryChunkDensityWavelengthMeters = 12_000d;
    public const double HillCountryChunkStrengthWavelengthMeters = 10_000d;
    public const double HillCountryChunkSizeWavelengthMeters = 12_000d;
    public const double HillCountryChunkCellSpacingSmallMeters = 400d;
    public const double HillCountryChunkCellSpacingLargeMeters = 900d;
    public const double HillCountryChunkAmplitudeMinMeters = 25d;
    public const double HillCountryChunkAmplitudeMaxMeters = 55d;
    public const double HillCountryChunkDensityThreshold = 0.30d;
    public const double HillCountryChunkBulgeEdgeMin = 0.20d;
    public const double HillCountryChunkBulgeEdgeMax = 0.50d;
    public const double HillCountryChunkWorleyNormalizer = 0.42d;
    public const double HillCountryChunkCellGainMin = 0.5d;
    public const double HillCountryChunkCellGainMax = 1.0d;
}
