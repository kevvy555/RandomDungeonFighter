using System.Runtime.InteropServices;
using Godot;
using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Coordinates.Geometry;
using MineIT.WorldGeneration.Planet.Archetypes;
using MineIT.WorldGeneration.Planet.Definition;
using MineIT.WorldGeneration.Planet.Profiles;
using MineIT.WorldGeneration.Planet.Types;
using MineIT.WorldGeneration.Terrain.Biomes;
using MineIT.WorldGeneration.Terrain.Chunks;
using MineIT.WorldGeneration.Terrain.Debug;
using MineIT.WorldGeneration.Terrain.Decoration.Forest;
using MineIT.WorldGeneration.Terrain.Decoration.Interpolation;
using MineIT.WorldGeneration.Terrain.Features.Basins;
using MineIT.WorldGeneration.Terrain.Features.Mountains;
using MineIT.WorldGeneration.Terrain.Features.Shared;
using MineIT.WorldGeneration.Terrain.Height;
using MineIT.WorldGeneration.Terrain.Hydrology;
using MineIT.WorldGeneration.Terrain.Sampling;

namespace MineIT.Godot.GraphicsEngine.Rendering.Terrain;

[StructLayout(LayoutKind.Sequential, Pack = 4)]
public struct TerrainSurfaceVertex : IEquatable<TerrainSurfaceVertex>
{
    public Vector3 Position;

    public Vector3 Normal;

    // TexCoord0: ground texture UV.
    public Vector2 TextureCoordinate;

    // TexCoord1: unpaired biome weights (BarrenRock, Forest).
    public Vector2 BiomeBarrenRockForest;

    // TexCoord2: overlay mask factors (slope-rock, mountain-top snow).
    public Vector2 MaskSlopeSnow;

    // TexCoord3: unpaired biome weights (Wetland, Desert).
    // In diagnostic render mode this channel carries baked color R,G (see TerrainDiagnosticVertexColorComputeColor).
    public Vector2 BiomeWetlandDesert;

    // TexCoord4: unpaired biome weights (IceField, CryogenicField).
    // In diagnostic render mode this channel carries baked color B in .x.
    public Vector2 BiomeIceFieldCryogenic;

    // TexCoord7: unpaired biome weights (VolcanicRock, LavaPlain).
    public Vector2 BiomeVolcanicLava;

    // TexCoord8: unpaired biome weights (AshPlain, ToxicWasteland).
    public Vector2 BiomeAshToxic;

    // TexCoord9: unpaired biome weights (SnowPlain, Tundra).
    public Vector2 BiomeSnowTundra;

    // TexCoord10: unpaired biome weights (Grassland, RockyOutcrop).
    public Vector2 BiomeGrasslandRockyOutcrop;

    // TexCoord11: overlay mask factor (beach) in .x; .y reserved.
    public Vector2 MaskBeach;

    public bool Equals(TerrainSurfaceVertex other)
    {
        return Position.Equals(other.Position)
            && Normal.Equals(other.Normal)
            && TextureCoordinate.Equals(other.TextureCoordinate)
            && BiomeBarrenRockForest.Equals(other.BiomeBarrenRockForest)
            && MaskSlopeSnow.Equals(other.MaskSlopeSnow)
            && BiomeWetlandDesert.Equals(other.BiomeWetlandDesert)
            && BiomeIceFieldCryogenic.Equals(other.BiomeIceFieldCryogenic)
            && BiomeVolcanicLava.Equals(other.BiomeVolcanicLava)
            && BiomeAshToxic.Equals(other.BiomeAshToxic)
            && BiomeSnowTundra.Equals(other.BiomeSnowTundra)
            && BiomeGrasslandRockyOutcrop.Equals(other.BiomeGrasslandRockyOutcrop)
            && MaskBeach.Equals(other.MaskBeach);
    }

    public override bool Equals(object? obj) => obj is TerrainSurfaceVertex other && Equals(other);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Position);
        hash.Add(Normal);
        hash.Add(TextureCoordinate);
        hash.Add(BiomeBarrenRockForest);
        hash.Add(MaskSlopeSnow);
        hash.Add(BiomeWetlandDesert);
        hash.Add(BiomeIceFieldCryogenic);
        hash.Add(BiomeVolcanicLava);
        hash.Add(BiomeAshToxic);
        hash.Add(BiomeSnowTundra);
        hash.Add(BiomeGrasslandRockyOutcrop);
        hash.Add(MaskBeach);
        return hash.ToHashCode();
    }
}
