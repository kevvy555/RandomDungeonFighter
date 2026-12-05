using System.Collections.Generic;
using MineIT.WorldGeneration.Terrain.Decoration.Forest;
using MineIT.WorldGeneration.Terrain.Decoration.Rocks;

namespace MineIT.WorldGeneration.Terrain.Chunks;

public sealed record DecorationChunkResult(
    IReadOnlyList<ForestTreeInstance> Vegetation,
    IReadOnlyList<SurfaceRockInstance> Rocks);
