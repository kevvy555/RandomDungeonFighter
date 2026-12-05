namespace MineIT.WorldGeneration.Terrain.Biomes;

public readonly record struct SurfaceClimateBiomeBlendWeights(
    double BarrenRock,
    double Forest,
    double Wetland,
    double Desert,
    double IceField,
    double CryogenicField,
    double VolcanicRock,
    double LavaPlain,
    double AshPlain,
    double SnowPlain,
    double Tundra,
    double Grassland,
    double RockyOutcrop,
    double ToxicWasteland,
    double Beach)
{
    public static SurfaceClimateBiomeBlendWeights None => default;

    public static SurfaceClimateBiomeBlendWeights FromAffinities(SurfaceClimateBiomeAffinities affinities) =>
        new SurfaceClimateBiomeBlendWeights(
            affinities.BarrenRock,
            affinities.Forest,
            affinities.Wetland,
            affinities.Desert,
            affinities.IceField,
            affinities.CryogenicField,
            affinities.VolcanicRock,
            affinities.LavaPlain,
            affinities.AshPlain,
            affinities.SnowPlain,
            affinities.Tundra,
            affinities.Grassland,
            affinities.RockyOutcrop,
            affinities.ToxicWasteland,
            affinities.Beach).Normalized();

    public static SurfaceClimateBiomeBlendWeights ForDominantBiome(SurfaceBiome biome) =>
        FromAffinities(SurfaceClimateBiomeAffinities.ForDominantBiome(biome));

    public SurfaceClimateBiomeBlendWeights Normalized()
    {
        var sum = Sum();
        if (sum <= 1e-9)
            return None;

        return new SurfaceClimateBiomeBlendWeights(
            BarrenRock / sum,
            Forest / sum,
            Wetland / sum,
            Desert / sum,
            IceField / sum,
            CryogenicField / sum,
            VolcanicRock / sum,
            LavaPlain / sum,
            AshPlain / sum,
            SnowPlain / sum,
            Tundra / sum,
            Grassland / sum,
            RockyOutcrop / sum,
            ToxicWasteland / sum,
            Beach / sum);
    }

    public double Sum() =>
        BarrenRock
        + Forest
        + Wetland
        + Desert
        + IceField
        + CryogenicField
        + VolcanicRock
        + LavaPlain
        + AshPlain
        + SnowPlain
        + Tundra
        + Grassland
        + RockyOutcrop
        + ToxicWasteland
        + Beach;

    public double MaxWeight()
    {
        return Math.Max(
            Math.Max(Math.Max(BarrenRock, Forest), Math.Max(Wetland, Desert)),
            Math.Max(
                Math.Max(Math.Max(IceField, CryogenicField), Math.Max(VolcanicRock, LavaPlain)),
                Math.Max(
                    Math.Max(Math.Max(AshPlain, SnowPlain), Math.Max(Tundra, Grassland)),
                    Math.Max(Math.Max(RockyOutcrop, ToxicWasteland), Beach))));
    }

    public double ResolveWeight(SurfaceBiome biome) =>
        biome switch
        {
            SurfaceBiome.BarrenRock => BarrenRock,
            SurfaceBiome.Forest => Forest,
            SurfaceBiome.Wetland => Wetland,
            SurfaceBiome.Desert => Desert,
            SurfaceBiome.IceField => IceField,
            SurfaceBiome.CryogenicField => CryogenicField,
            SurfaceBiome.VolcanicRock => VolcanicRock,
            SurfaceBiome.LavaPlain => LavaPlain,
            SurfaceBiome.AshPlain => AshPlain,
            SurfaceBiome.SnowPlain => SnowPlain,
            SurfaceBiome.Tundra => Tundra,
            SurfaceBiome.Grassland => Grassland,
            SurfaceBiome.RockyOutcrop => RockyOutcrop,
            SurfaceBiome.ToxicWasteland => ToxicWasteland,
            SurfaceBiome.Beach => Beach,
            _ => 0d,
        };
}
