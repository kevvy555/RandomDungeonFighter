using MineIT.WorldGeneration.Terrain.Biomes;
using MineIT.WorldGeneration.Terrain.Coastal;

namespace MineIT.WorldGeneration.Maps.Coastal;

public readonly record struct CoastalMapEvaluation(
    CoastalRealm Realm,
    CoastalBand Band,
    SeaBiome SeaBiome = SeaBiome.None);
