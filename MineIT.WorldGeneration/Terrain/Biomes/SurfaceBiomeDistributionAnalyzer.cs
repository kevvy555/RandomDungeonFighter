
namespace MineIT.WorldGeneration.Terrain.Biomes;

public sealed record SurfaceLandformDistribution(
    IReadOnlyDictionary<SurfaceLandform, int> TotalCounts,
    IReadOnlyDictionary<SurfaceLandform, int> DryLandCounts,
    int TotalSamples,
    int DryLandSamples)
{
    public double GetTotalRatio(SurfaceLandform landform) =>
        TotalSamples == 0 ? 0d : TotalCounts.GetValueOrDefault(landform) / (double)TotalSamples;

    public double GetDryLandRatio(SurfaceLandform landform) =>
        DryLandSamples == 0 ? 0d : DryLandCounts.GetValueOrDefault(landform) / (double)DryLandSamples;

    public string FormatTotalPercentages(params SurfaceLandform[] landforms) =>
        string.Join("  ", landforms.Select(FormatTotalPercentage));

    public string FormatDryLandPercentages(params SurfaceLandform[] landforms) =>
        string.Join("  ", landforms.Select(FormatDryLandPercentage));

    private string FormatTotalPercentage(SurfaceLandform landform) =>
        $"{landform} {GetTotalRatio(landform):P0}";

    private string FormatDryLandPercentage(SurfaceLandform landform) =>
        $"{landform} {GetDryLandRatio(landform):P0}";
}

public sealed record SurfaceClimateBiomeDistribution(
    IReadOnlyDictionary<SurfaceBiome, int> TotalCounts,
    IReadOnlyDictionary<SurfaceBiome, int> DryLandCounts,
    int TotalSamples,
    int DryLandSamples)
{
    public double GetTotalRatio(SurfaceBiome biome) =>
        TotalSamples == 0 ? 0d : TotalCounts.GetValueOrDefault(biome) / (double)TotalSamples;

    public double GetDryLandRatio(SurfaceBiome biome) =>
        DryLandSamples == 0 ? 0d : DryLandCounts.GetValueOrDefault(biome) / (double)DryLandSamples;

    public string FormatTotalPercentages(params SurfaceBiome[] biomes) =>
        string.Join("  ", biomes.Select(b => $"{b} {GetTotalRatio(b):P0}"));

    public string FormatDryLandPercentages(params SurfaceBiome[] biomes) =>
        string.Join("  ", biomes.Select(b => $"{b} {GetDryLandRatio(b):P0}"));
}

public sealed record SurfaceBiomeDistribution(
    SurfaceLandformDistribution Landforms,
    SurfaceClimateBiomeDistribution ClimateBiomes);

public sealed class SurfaceBiomeDistributionAnalyzer
{
    public SurfaceBiomeDistribution Analyze(
        IPlanetSurfaceSampler provider,
        PlanetDefinition planet,
        double gridStep = 0.08d,
        double gridExtent = 0.8d)
    {
        var landformTotalCounts = new Dictionary<SurfaceLandform, int>();
        var landformDryLandCounts = new Dictionary<SurfaceLandform, int>();
        var climateTotalCounts = new Dictionary<SurfaceBiome, int>();
        var climateDryLandCounts = new Dictionary<SurfaceBiome, int>();
        var totalSamples = 0;
        var dryLandSamples = 0;

        foreach (CubeSphereFaceId face in Enum.GetValues<CubeSphereFaceId>())
        {
            for (var u = -gridExtent; u <= gridExtent; u += gridStep)
            {
                for (var v = -gridExtent; v <= gridExtent; v += gridStep)
                {
                    var address = new CubeSphereSurfaceAddress(face, u, v, 0d);
                    var sample = provider.Sample(new SurfaceSampleRequest(planet.PlanetId, address));
                    totalSamples++;
                    landformTotalCounts[sample.Landform] = landformTotalCounts.GetValueOrDefault(sample.Landform) + 1;
                    climateTotalCounts[sample.Biome] = climateTotalCounts.GetValueOrDefault(sample.Biome) + 1;

                    if (!IsDryLandLandform(sample.Landform))
                        continue;

                    dryLandSamples++;
                    landformDryLandCounts[sample.Landform] = landformDryLandCounts.GetValueOrDefault(sample.Landform) + 1;
                    if (sample.Biome != SurfaceBiome.None)
                        climateDryLandCounts[sample.Biome] = climateDryLandCounts.GetValueOrDefault(sample.Biome) + 1;
                }
            }
        }

        return new SurfaceBiomeDistribution(
            new SurfaceLandformDistribution(landformTotalCounts, landformDryLandCounts, totalSamples, dryLandSamples),
            new SurfaceClimateBiomeDistribution(climateTotalCounts, climateDryLandCounts, totalSamples, dryLandSamples));
    }

    private static bool IsDryLandLandform(SurfaceLandform landform) =>
        landform is SurfaceLandform.Mountains
            or SurfaceLandform.Hills
            or SurfaceLandform.Plains
            or SurfaceLandform.Basin;
}
