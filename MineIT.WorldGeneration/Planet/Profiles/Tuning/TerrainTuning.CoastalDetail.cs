namespace MineIT.WorldGeneration.Planet.Profiles;

internal static partial class TerrainTuning
{
    /// <summary>Horizontal wavelength for coastal macro-shelf detail that perturbs the land/ocean boundary.</summary>
    public const double CoastalDetailWavelengthMeters = 24_000d;

    /// <summary>Peak amplitude of coastal macro-shelf detail at sea level.</summary>
    public const double CoastalDetailAmplitudeMeters = 60d;

    /// <summary>Macro-shelf distance from sea level at which coastal detail falls to near zero.</summary>
    public const double CoastalDetailFalloffMeters = 150d;

    /// <summary>Land slope (m/m) below which the coast is treated as a gentle beach.</summary>
    public const double CoastalBeachMaxSlope = 0.04d;

    /// <summary>Land slope (m/m) at or above which hills keep cliff/talus shaping at the coast.</summary>
    public const double CoastalCliffMinSlope = 0.12d;

    /// <summary>Strength of the land-side beach ramp that eases gentle coasts toward the intertidal profile.</summary>
    public const double CoastalBeachRampStrength = 1d;

    /// <summary>Minimum macro-shelf gradient used when estimating analytic shore distance.</summary>
    public const double CoastalShoreDistanceMinGradient = 1e-6d;

    /// <summary>Finite-difference spacing for macro-shelf gradient and shore-distance estimation.</summary>
    public const double CoastalShoreDistanceGradientSpacingMeters = 2_000d;

    /// <summary>Analytic shore distance begins blending toward the baked distance map beyond this distance.</summary>
    public const double CoastalShoreDistanceBlendStartKilometers = 50d;

    /// <summary>Analytic shore distance is fully replaced by the baked distance map beyond this distance.</summary>
    public const double CoastalShoreDistanceBlendEndKilometers = 250d;
}
