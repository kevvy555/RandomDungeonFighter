using MineIT.WorldGeneration.Planet.Calibration;
using MineIT.WorldGeneration.Planet.Derived;
using MineIT.WorldGeneration.Planet.Profiles;

namespace MineIT.WorldGeneration.Planet.Create;

public sealed record PlanetCreateTuning
{
    public TerrainGenerationFeatureFlags FeatureFlags { get; init; } =
        TerrainGenerationFeatureFlags.Default;

    public SeaLevelCalibrationTuning SeaLevelCalibration { get; init; } =
        SeaLevelCalibrationTuning.Default;

    public UniverseGenerationTuning Universe { get; init; } = new();

    public GalaxyGenerationTuning Galaxy { get; init; } = new();

    public PlanetDerivedChainTuning DerivedChains { get; init; } = PlanetDerivedChainTuning.Default;

    public static PlanetCreateTuning Default { get; } = new();
}
