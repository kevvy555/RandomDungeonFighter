
namespace MineIT.WorldGeneration.Terrain.Height;

internal readonly record struct FeatureMountainContribution(double Meters, double UpliftMask)
{
    public static FeatureMountainContribution None => new(0d, 0d);
}
