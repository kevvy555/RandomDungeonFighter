using MineIT.WorldGeneration.Maps.Moisture;
using MineIT.WorldGeneration.Maps.Temperature;
using MineIT.WorldGeneration.Terrain.Biomes;
using MineIT.WorldGeneration.Terrain.Hydrology;

namespace MineIT.WorldGeneration.Terrain.Cover;

internal static class SurfaceCoverProfileResolver
{
    public static SurfaceCoverProfile Resolve(SurfaceCoverProfileRequest request)
    {
        if (request.Biome is SurfaceBiome.Forest or SurfaceBiome.Wetland)
            return BuildForestWetlandProfile(request);

        if (request.Biome == SurfaceBiome.Desert || request.Biome == SurfaceBiome.Beach)
            return BuildDesertProfile(request);

        if (TemperatureBandMapper.IsIceFieldBand(request.TemperatureBand)
            && request.Hydrosphere == SurfaceHydrosphere.FrozenWater)
            return BuildIceSheetProfile(request);

        if (request.Biome == SurfaceBiome.BarrenRock
            && request.Landform == SurfaceLandform.Mountains)
            return BuildBarrenMountainProfile(request);

        return BuildDefaultRockyProfile(request);
    }

    private static SurfaceCoverProfile BuildForestWetlandProfile(SurfaceCoverProfileRequest request)
    {
        var litter = SampleThickness(request, layerIndex: 0, min: 0d, max: 0.3d);
        var topsoil = SampleThickness(request, layerIndex: 1, min: 0.3d, max: 2.5d);
        var subsoil = SampleThickness(request, layerIndex: 2, min: 2.5d, max: 6d);
        var layers = new[]
        {
            new SurfaceCoverLayer("litter", litter),
            new SurfaceCoverLayer("topsoil", topsoil - 0.3d),
            new SurfaceCoverLayer("subsoil", subsoil - topsoil),
        };
        return new SurfaceCoverProfile(layers, litter + (topsoil - 0.3d) + (subsoil - topsoil));
    }

    private static SurfaceCoverProfile BuildDesertProfile(SurfaceCoverProfileRequest request)
    {
        var looseSand = SampleThickness(request, layerIndex: 0, min: 0d, max: 8d);
        var compactedSand = SampleThickness(request, layerIndex: 1, min: 8d, max: 20d);
        var layers = new[]
        {
            new SurfaceCoverLayer("loose_sand", looseSand),
            new SurfaceCoverLayer("compacted_sand", compactedSand - looseSand),
        };
        return new SurfaceCoverProfile(layers, compactedSand);
    }

    private static SurfaceCoverProfile BuildIceSheetProfile(SurfaceCoverProfileRequest request)
    {
        var snowIce = SampleThickness(request, layerIndex: 0, min: 0d, max: 3d);
        var firn = SampleThickness(request, layerIndex: 1, min: 3d, max: 15d);
        var layers = new[]
        {
            new SurfaceCoverLayer("snow_ice", snowIce),
            new SurfaceCoverLayer("firn", firn - snowIce),
        };
        return new SurfaceCoverProfile(layers, firn);
    }

    private static SurfaceCoverProfile BuildBarrenMountainProfile(SurfaceCoverProfileRequest request)
    {
        var regolith = SampleThickness(request, layerIndex: 0, min: 0d, max: 1d);
        var fracturedRock = SampleThickness(request, layerIndex: 1, min: 1d, max: 8d);
        var layers = new[]
        {
            new SurfaceCoverLayer("regolith", regolith),
            new SurfaceCoverLayer("fractured_rock", fracturedRock - regolith),
        };
        return new SurfaceCoverProfile(layers, fracturedRock);
    }

    private static SurfaceCoverProfile BuildDefaultRockyProfile(SurfaceCoverProfileRequest request)
    {
        var soil = SampleThickness(request, layerIndex: 0, min: 0d, max: 1.5d);
        var weatheredRock = SampleThickness(request, layerIndex: 1, min: 1.5d, max: 5d);
        var layers = new[]
        {
            new SurfaceCoverLayer("soil", soil),
            new SurfaceCoverLayer("weathered_rock", weatheredRock - soil),
        };
        return new SurfaceCoverProfile(layers, weatheredRock);
    }

    private static double SampleThickness(
        SurfaceCoverProfileRequest request,
        int layerIndex,
        double min,
        double max)
    {
        var noise = SpatialCoverNoise.Sample01(request.PlanetSeed, request.CellU, request.CellV, layerIndex);
        return min + ((max - min) * noise);
    }
}

internal readonly record struct SurfaceCoverProfileRequest(
    int PlanetSeed,
    double CellU,
    double CellV,
    SurfaceLandform Landform,
    SurfaceBiome Biome,
    MoistureBand MoistureBand,
    SurfaceHydrosphere Hydrosphere,
    TemperatureBand TemperatureBand);

internal static class SpatialCoverNoise
{
    public static double Sample01(int planetSeed, double cellU, double cellV, int layerIndex)
    {
        unchecked
        {
            var hash = planetSeed;
            hash = (hash * 397) ^ (int)Math.Floor(cellU * 10_000d);
            hash = (hash * 397) ^ (int)Math.Floor(cellV * 10_000d);
            hash = (hash * 397) ^ layerIndex;
            return (uint)hash / (double)uint.MaxValue;
        }
    }
}
