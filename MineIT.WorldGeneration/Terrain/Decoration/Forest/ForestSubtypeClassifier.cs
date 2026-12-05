
using MineIT.WorldGeneration.Maps.Moisture;
using MineIT.WorldGeneration.Maps.Temperature;

namespace MineIT.WorldGeneration.Terrain.Decoration.Forest;

public readonly record struct ForestSubtypeClassificationRequest(
    SurfaceSample Sample,
    int TerrainSeed,
    CubeSphereFaceId Face,
    int RegionBlockX,
    int RegionBlockZ);

public static class ForestSubtypeClassifier
{
    private const int RegionBlockCells = 4;
    private const double RiverEdgeBasinStrengthThreshold = 0.40d;
    private const double RiverEdgeMoistureThreshold = 0.58d;

    public static ForestSubtype Classify(ForestSubtypeClassificationRequest request)
    {
        var sample = request.Sample;
        var moisture = sample.Moisture;
        var band = sample.MoistureBand;
        var temp = sample.TemperatureBand;
        var tempCategory = TemperatureBandMapper.ToGameplayCategory(temp);
        var landform = sample.Landform;
        var basinStrength = sample.BasinStrength;

        if (band == MoistureBand.Arid || moisture < 0.17d)
            return ForestSubtype.DeadDyingForest;

        if (band is MoistureBand.Arid or MoistureBand.Dry
            && moisture < 0.30d
            && TemperatureBandMapper.SupportsGrassland(tempCategory))
            return ForestSubtype.BurntRegrowthForest;

        if (moisture >= 0.84d && tempCategory == TemperatureGameplayCategory.Temperate)
            return ForestSubtype.AncientGiantForest;

        if (moisture >= 0.82d && tempCategory is TemperatureGameplayCategory.Warm or TemperatureGameplayCategory.Hot)
            return ForestSubtype.DenseTropicalJungle;

        if (moisture >= 0.78d && tempCategory == TemperatureGameplayCategory.Warm)
            return ForestSubtype.GiantTemperateRainforest;

        if (moisture >= 0.74d && tempCategory == TemperatureGameplayCategory.Cold)
            return ForestSubtype.AncientEvergreenGiantForest;

        if (moisture >= 0.66d && landform is SurfaceLandform.Hills or SurfaceLandform.Mountains)
            return ForestSubtype.TallStraightGiantForest;

        if (band is MoistureBand.Wet or MoistureBand.Saturated
            && moisture >= RiverEdgeMoistureThreshold
            && basinStrength >= RiverEdgeBasinStrengthThreshold)
            return ForestSubtype.RiverEdgeForest;

        if (band is MoistureBand.Wet or MoistureBand.Saturated && moisture >= 0.68d)
            return ForestSubtype.WetWoodland;

        if (band == MoistureBand.Wet && moisture >= 0.62d && tempCategory == TemperatureGameplayCategory.Temperate)
            return ForestSubtype.DenseOldForest;

        if (tempCategory is TemperatureGameplayCategory.Warm or TemperatureGameplayCategory.Hot && moisture >= 0.45d)
            return ForestSubtype.BroadleafForest;

        if (tempCategory == TemperatureGameplayCategory.Temperate && band == MoistureBand.Moderate)
            return ClassifyTemperateModerateForest(landform, moisture);

        if (tempCategory == TemperatureGameplayCategory.Cold && band is MoistureBand.Wet or MoistureBand.Moderate)
            return ClassifyColdModerateForest(landform, moisture);

        if (band == MoistureBand.Dry && moisture < 0.42d)
            return ForestSubtype.OpenWoodland;

        if (moisture < 0.40d)
            return ForestSubtype.LightWoodlandForest;

        if (moisture < 0.48d)
            return ForestSubtype.YoungRegrowthForest;

        return ForestSubtype.TemperateMixedForest;
    }

    public static int ToRegionBlock(int cellCoordinate) =>
        cellCoordinate >= 0
            ? cellCoordinate / RegionBlockCells
            : (cellCoordinate - RegionBlockCells + 1) / RegionBlockCells;

    private static ForestSubtype ClassifyTemperateModerateForest(SurfaceLandform landform, double moisture)
    {
        if (landform == SurfaceLandform.Plains)
            return moisture < 0.38d ? ForestSubtype.LightWoodlandForest : ForestSubtype.SmoothCanopyForest;

        if (landform == SurfaceLandform.Hills)
            return moisture < 0.38d ? ForestSubtype.YoungRegrowthForest : ForestSubtype.TemperateMixedForest;

        return moisture < 0.38d ? ForestSubtype.OpenWoodland : ForestSubtype.TemperateMixedForest;
    }

    private static ForestSubtype ClassifyColdModerateForest(SurfaceLandform landform, double moisture)
    {
        if (moisture >= 0.58d)
            return ForestSubtype.DarkEvergreenForest;

        if (landform == SurfaceLandform.Plains)
            return ForestSubtype.LightWoodlandForest;

        if (landform == SurfaceLandform.Hills)
            return ForestSubtype.TallNeedleleafForest;

        return ForestSubtype.YoungRegrowthForest;
    }
}
