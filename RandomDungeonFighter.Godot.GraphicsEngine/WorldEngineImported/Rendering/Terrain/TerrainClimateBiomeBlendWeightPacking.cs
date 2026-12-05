using Godot;
using MineIT.WorldGeneration.Terrain.Sampling;

namespace MineIT.Godot.GraphicsEngine.Rendering.Terrain;

/// <summary>
/// Per-vertex terrain splat weights for the single-layer biome blend. Each biome carries its own
/// weight (no 50/50 pairing); the paired <see cref="Vector2"/> fields are byte-packing only and map
/// to individual vertex texture-coordinate channels. Overlay mask factors (slope-rock, mountain-top
/// snow, beach) are geometry-driven and applied on top of the biome blend.
/// </summary>
public readonly record struct PackedTerrainSurfaceWeights(
    Vector2 BarrenRockForest,
    Vector2 WetlandDesert,
    Vector2 IceFieldCryogenic,
    Vector2 VolcanicLava,
    Vector2 AshToxic,
    Vector2 SnowTundra,
    Vector2 GrasslandRockyOutcrop,
    float SlopeFactor,
    float SnowFactor,
    float BeachOverlayFactor,
    float BeachBiomeWeight);

public static class TerrainClimateBiomeBlendWeightPacking
{
    public static PackedTerrainSurfaceWeights Pack(SurfaceSample sample)
    {
        var weights = sample.ClimateBiomeBlendWeights;
        return new PackedTerrainSurfaceWeights(
            new Vector2((float)weights.BarrenRock, (float)weights.Forest),
            new Vector2((float)weights.Wetland, (float)weights.Desert),
            new Vector2((float)weights.IceField, (float)weights.CryogenicField),
            new Vector2((float)weights.VolcanicRock, (float)weights.LavaPlain),
            new Vector2((float)weights.AshPlain, (float)weights.ToxicWasteland),
            new Vector2((float)weights.SnowPlain, (float)weights.Tundra),
            new Vector2((float)weights.Grassland, (float)weights.RockyOutcrop),
            TerrainSurfaceMaskFactors.ResolveSlopeFactor(sample),
            TerrainSurfaceMaskFactors.ResolveSnowFactor(sample),
            TerrainSurfaceMaskFactors.ResolveBeachOverlayFactor(sample),
            (float)weights.Beach);
    }
}
