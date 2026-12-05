
using MineIT.WorldGeneration.Planet.Profiles.Tuning;

namespace MineIT.WorldGeneration.Maps.Temperature;

/// <summary>
/// Direction.Y is treated as the planet north/south polar axis.
/// ClimateElevationMeters is the climate surface height (water level when wet, terrain height when dry), not terrain floor depth.
/// </summary>
public readonly record struct TemperatureSampleRequest(
    Vector3D Direction,
    double ClimateElevationMeters,
    double PlanetRadiusMeters,
    PlanetGenerationProfile Profile,
    int Seed,
    PlanetTemperatureBranchTuning BranchTuning);
