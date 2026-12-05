namespace MineIT.WorldGeneration.Terrain.Height;

internal readonly record struct HillCountryFieldSample(
    double Density01,
    double HeightEnvelope01,
    double WidthBias01,
    double Steepness01,
    double MicroRoughness01,
    double ChunkDensity01,
    double ChunkStrength01,
    double ChunkSize01,
    double ProvinceNorm,
    bool IsActive);
