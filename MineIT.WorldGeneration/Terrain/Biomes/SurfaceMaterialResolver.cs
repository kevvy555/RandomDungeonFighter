
namespace MineIT.WorldGeneration.Terrain.Biomes;

public static class SurfaceMaterialResolver
{
    public static SurfaceMaterial Resolve(
        PlanetDefinition planet,
        SurfaceLandform landform,
        SurfaceBiome biome,
        SurfaceLiquidKind liquidKind,
        SurfaceLiquidPhase liquidPhase)
    {
        if (landform == SurfaceLandform.Ocean)
            return SurfaceMaterial.WaterBed;

        // Inland lakes: rock bed (BarrenRock biome splat under transparent water).
        if (landform == SurfaceLandform.Lake)
            return SurfaceMaterial.Rock;

        if (biome == SurfaceBiome.LavaPlain || liquidKind == SurfaceLiquidKind.Lava)
            return SurfaceMaterial.Rock;

        return biome switch
        {
            SurfaceBiome.Forest => SurfaceMaterial.Soil,
            SurfaceBiome.Wetland => SurfaceMaterial.Soil,
            SurfaceBiome.Desert => SurfaceMaterial.Sand,
            SurfaceBiome.Beach => SurfaceMaterial.Sand,
            SurfaceBiome.IceField or SurfaceBiome.SnowPlain or SurfaceBiome.Tundra => SurfaceMaterial.Snow,
            SurfaceBiome.CryogenicField => SurfaceMaterial.Snow,
            SurfaceBiome.Grassland => SurfaceMaterial.Soil,
            SurfaceBiome.RockyOutcrop => SurfaceMaterial.Rock,
            SurfaceBiome.VolcanicRock or SurfaceBiome.BarrenRock or SurfaceBiome.AshPlain => SurfaceMaterial.Rock,
            SurfaceBiome.LavaPlain => SurfaceMaterial.Rock,
            _ => ResolveLandformMaterial(landform, liquidKind, liquidPhase),
        };
    }

    private static SurfaceMaterial ResolveLandformMaterial(
        SurfaceLandform landform,
        SurfaceLiquidKind liquidKind,
        SurfaceLiquidPhase liquidPhase)
    {
        if (liquidPhase == SurfaceLiquidPhase.FrozenSolid || liquidKind == SurfaceLiquidKind.FrozenWaterIce)
            return SurfaceMaterial.Snow;

        return landform switch
        {
            SurfaceLandform.Coast => SurfaceMaterial.Sand,
            SurfaceLandform.Mountains => SurfaceMaterial.Rock,
            SurfaceLandform.Hills => SurfaceMaterial.Soil,
            SurfaceLandform.Basin => liquidKind == SurfaceLiquidKind.None
                ? SurfaceMaterial.Soil
                : SurfaceMaterial.WaterBed,
            SurfaceLandform.Plains => SurfaceMaterial.Soil,
            _ => SurfaceMaterial.Soil,
        };
    }
}
