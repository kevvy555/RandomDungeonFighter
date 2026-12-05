namespace MineIT.WorldGeneration.Planet.Profiles;

internal static partial class TerrainTuning
{
    public const double BasinDepthMeters = 180d;
    public const double BasinWavelengthMeters = 9_500d;

    public const double MaxMountainPlacementSlope = 0.22d;
    public const double MaxLowlandBasinPlacementSlope = 0.10d;
    public const double MaxVolcanicBasinPlacementSlope = 0.28d;
    public const double MinBasinUphillReliefMeters = 3d;
    public const double MaxBasinDownhillDropMeters = 6d;
    public const double MaxFlatBasinRingSpreadMeters = 14d;
    public const int MinUphillRingSamples = 4;
    public const double MinBasinCenterDryClearanceMeters = 1d;
    public const double HighSeaLevelBasinPlacementThresholdMeters = 60d;
    public const double UnderwaterBasinFastRejectMarginMeters = 40d;
    public const double FeaturePlacementCellSizeMeters = 2_000d;
    public const double MaxLowlandBasinMountainMask = 0.45d;
    public const double MaxLowlandBasinMountainScoreFactor = 0.95d;
    public const double MaxLowlandBasinNormalizedElevation = 0.55d;
    public const double MaxLakeBedReliefMeters = 8d;
    public const double MaxLakeBedSlope = 0.06d;
}
