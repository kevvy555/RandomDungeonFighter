namespace MineIT.WorldGeneration.Terrain.Biomes;

public readonly record struct SurfaceLandformBlendWeights(
    double Plains,
    double Hills,
    double Mountains,
    double Coast,
    double Basin)
{
    public static SurfaceLandformBlendWeights PlainsOnly => new(1d, 0d, 0d, 0d, 0d);

    public SurfaceLandformBlendWeights Normalized()
    {
        var sum = Plains + Hills + Mountains + Coast + Basin;
        if (sum <= 1e-9)
            return PlainsOnly;

        return new SurfaceLandformBlendWeights(
            Plains / sum,
            Hills / sum,
            Mountains / sum,
            Coast / sum,
            Basin / sum);
    }

    public double Sum() => Plains + Hills + Mountains + Coast + Basin;
}
