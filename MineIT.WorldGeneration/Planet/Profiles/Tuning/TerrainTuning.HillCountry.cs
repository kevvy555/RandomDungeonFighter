namespace MineIT.WorldGeneration.Planet.Profiles;

internal static partial class TerrainTuning
{
    public const double HillCountryProvinceActiveNormMin = 0d;
    // EXTREME TUNE-DOWN START: full province weight — dial ProvinceWeightFloor down first for quiet belts.
    public const double HillCountryProvinceWeightFloor = 1d;
    public const double HillCountryDensityWavelengthMeters = 15_000d;
    public const double HillCountryHeightEnvelopeWavelengthMeters = 25_000d;
    public const double HillCountryWidthBiasWavelengthMeters = 20_000d;
    public const double HillCountrySlopeWavelengthMeters = 18_000d;
    public const double HillCountryBumpSpacingDenseWavelengthMeters = 2_200d;
    public const double HillCountryBumpSpacingSparseWavelengthMeters = 12_000d;
    public const double HillCountryBumpWavelengthMinMeters = 3_000d;
    public const double HillCountryBumpWavelengthMaxMeters = 8_000d;
    public const int HillCountryBumpNoiseOctaves = 2;
    public const double HillCountryBumpNoisePersistence = 0.32d;
    public const double HillCountryBumpShapingExponentGentle = 0.7d;
    public const double HillCountryBumpShapingExponentSteep = 3.5d;
    public const double HillCountrySlopeTransitionMin = 0.45d;
    public const double HillCountrySlopeTransitionMax = 0.05d;
    public const double HillCountrySlopeContrastGainMax = 10d;
    // Softened creases — 0 made hard needle folds on billow flanks.
    public const double HillCountryBumpCreaseSoftness = 0.08d;
    public const double HillCountryBillowOutputNormalizationGain = 1.65d;
    public const double HillCountryNarrowMoundHeightScale = 1d;
    // TUNE-DOWN: 6000 → 3000 → 1500. Lows/flat vs hill pattern kept; only peak height cut.
    public const double HillCountryBumpAmplitudeMinMeters = 1_500d;
    public const double HillCountryBumpAmplitudeMaxMeters = 1_500d;
    public const double HillCountryHeightEnvelopeMaxMin = 1d;
    public const double HillCountryHeightEnvelopeMax = 1d;
    // EXTREME TUNE-DOWN START: no short/tall contrast — lower toward ~0.35 when amp is settled.
    public const double HillCountryHeightScaleMin = 1d;
    public const double HillCountryBroadHillAttenuation = 0.05d;
    public const double HillCountryRollingHillAttenuation = 0.05d;
    public const double HillCountryLocalHillAttenuation = 0d;
}
