namespace MineIT.WorldGeneration.Terrain.Height;

internal readonly record struct HillRegionContext(
    double Gain,
    double ProvinceNorm,
    bool IsOnLand)
{
    internal static HillRegionContext Neutral { get; } = new(1d, 0d, false);
}
