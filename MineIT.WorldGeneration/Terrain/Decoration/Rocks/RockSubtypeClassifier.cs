using MineIT.WorldGeneration.Terrain.Biomes;
using MineIT.WorldGeneration.Terrain.Features.Shared;
using MineIT.WorldGeneration.Terrain.Sampling;

namespace MineIT.WorldGeneration.Terrain.Decoration.Rocks;

/// <summary>
/// Determines which rock subtype should appear at a specific cell based on terrain properties.
/// </summary>
public static class RockSubtypeClassifier
{
    public static RockSubtype Classify(SurfaceSample sample, ulong deterministicSeed)
    {
        var biome = sample.Biome;
        var landform = sample.Landform;

        if (biome == SurfaceBiome.RockyOutcrop)
            return deterministicSeed % 4 == 0 ? RockSubtype.WeatheredLimestoneSlab : RockSubtype.RockyOutcropBlock;

        if (biome == SurfaceBiome.BarrenRock)
            return deterministicSeed % 3 == 0 ? RockSubtype.SandstonePlate : RockSubtype.BarrenRubble;

        if (biome == SurfaceBiome.Grassland)
        {
            if (sample.Slope < 0.15d)
                return deterministicSeed % 3 == 0 ? RockSubtype.PlainsScatterStone : RockSubtype.FieldCobble;
            return RockSubtype.FieldCobble;
        }

        if (landform == SurfaceLandform.Hills)
            return deterministicSeed % 3 == 0 ? RockSubtype.WeatheredLimestoneSlab : RockSubtype.ForestFringeStone;

        if (landform == SurfaceLandform.Mountains)
        {
            // Simple proxy for "80% to snowline": TemperatureC < 3d
            if (sample.TemperatureC < 3d)
                return RockSubtype.AlpineBoulder;
            return RockSubtype.MountainTalusCluster;
        }

        if (biome == SurfaceBiome.Desert)
            return RockSubtype.DesertLagStone;

        if (biome == SurfaceBiome.Tundra)
            return RockSubtype.TundraFrostShatter;

        if (biome == SurfaceBiome.Beach)
            return RockSubtype.BeachPebble;

        if (biome == SurfaceBiome.Wetland)
            return RockSubtype.WetlandErratic;

        if (biome == SurfaceBiome.VolcanicRock)
            return RockSubtype.VolcanicBasaltChunk;

        if (biome == SurfaceBiome.AshPlain)
            return RockSubtype.AshPlainScoria;

        return RockSubtype.FieldCobble;
    }
}
