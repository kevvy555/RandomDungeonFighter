
namespace MineIT.WorldGeneration.Terrain.Biomes;

public readonly record struct SurfaceClimateBiomeAffinities(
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
    public static SurfaceClimateBiomeAffinities None => default;

    public static SurfaceClimateBiomeAffinities ForDominantBiome(SurfaceBiome biome)
    {
        return biome switch
        {
            SurfaceBiome.BarrenRock => new SurfaceClimateBiomeAffinities(1d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d),
            SurfaceBiome.Forest => new SurfaceClimateBiomeAffinities(0d, 1d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d),
            SurfaceBiome.Wetland => new SurfaceClimateBiomeAffinities(0d, 0d, 1d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d),
            SurfaceBiome.Desert => new SurfaceClimateBiomeAffinities(0d, 0d, 0d, 1d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d),
            SurfaceBiome.IceField => new SurfaceClimateBiomeAffinities(0d, 0d, 0d, 0d, 1d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d),
            SurfaceBiome.CryogenicField => new SurfaceClimateBiomeAffinities(0d, 0d, 0d, 0d, 0d, 1d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d),
            SurfaceBiome.VolcanicRock => new SurfaceClimateBiomeAffinities(0d, 0d, 0d, 0d, 0d, 0d, 1d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d),
            SurfaceBiome.LavaPlain => new SurfaceClimateBiomeAffinities(0d, 0d, 0d, 0d, 0d, 0d, 0d, 1d, 0d, 0d, 0d, 0d, 0d, 0d, 0d),
            SurfaceBiome.AshPlain => new SurfaceClimateBiomeAffinities(0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 1d, 0d, 0d, 0d, 0d, 0d, 0d),
            SurfaceBiome.SnowPlain => new SurfaceClimateBiomeAffinities(0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 1d, 0d, 0d, 0d, 0d, 0d),
            SurfaceBiome.Tundra => new SurfaceClimateBiomeAffinities(0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 1d, 0d, 0d, 0d, 0d),
            SurfaceBiome.Grassland => new SurfaceClimateBiomeAffinities(0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 1d, 0d, 0d, 0d),
            SurfaceBiome.RockyOutcrop => new SurfaceClimateBiomeAffinities(0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 1d, 0d, 0d),
            SurfaceBiome.ToxicWasteland => new SurfaceClimateBiomeAffinities(0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 1d, 0d),
            SurfaceBiome.Beach => new SurfaceClimateBiomeAffinities(0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 1d),
            _ => None,
        };
    }

    public double ResolveAffinity(SurfaceBiome biome) =>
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

    public double ResolveTransitionBlend(SurfaceBiome primaryBiome, SurfaceBiome secondaryBiome)
    {
        if (primaryBiome == secondaryBiome)
            return 0d;

        var primaryScore = ResolveAffinity(primaryBiome);
        var secondaryScore = ResolveAffinity(secondaryBiome);
        var sum = primaryScore + secondaryScore;
        if (sum <= 1e-9)
            return 0d;

        return secondaryScore / sum;
    }
}
