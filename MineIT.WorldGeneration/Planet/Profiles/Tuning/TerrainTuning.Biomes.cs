namespace MineIT.WorldGeneration.Planet.Profiles;

internal static partial class TerrainTuning
{
    public const double MountainBiomeScoreThreshold = 0.66d;
    public const double HillsBiomeScoreThreshold = 0.3d;
    public const double MountainLandFraction = 0.20d;
    public const double HillsOfRemainingLandFraction = 0.50d;
    public const double ScoreBlendHalfWidth = 0.08d;
    public const double BasinMaskBlendStart = 0.50d;
    public const double BasinMaskBlendEnd = 0.66d;
    public const double ShoreCoastBandMeters = 4d;
    public const double DeepWaterDepthMeters = 0.5d;
}
