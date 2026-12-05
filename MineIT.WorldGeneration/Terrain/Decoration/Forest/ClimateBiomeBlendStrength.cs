
namespace MineIT.WorldGeneration.Terrain.Decoration.Forest;

public static class ClimateBiomeBlendStrength
{
    public static float Resolve(SurfaceLandform landform, SurfaceBiome biome)
    {
        if (biome == SurfaceBiome.None)
            return 0f;

        return landform switch
        {
            SurfaceLandform.Ocean or SurfaceLandform.Lake or SurfaceLandform.Coast => 0.85f,
            SurfaceLandform.Mountains => 0.55f,
            SurfaceLandform.Hills => 0.75f,
            _ => 0.90f,
        };
    }
}
