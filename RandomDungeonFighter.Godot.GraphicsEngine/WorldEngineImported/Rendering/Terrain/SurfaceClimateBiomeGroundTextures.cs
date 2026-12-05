using MineIT.Godot.GraphicsEngine.Rendering.PlanetGlobe;
using global::Godot;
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

public sealed class SurfaceClimateBiomeGroundTextures
{
    public SurfaceClimateBiomeGroundTextures(
        Texture2D barrenRock,
        Texture2D forest,
        Texture2D wetland,
        Texture2D desert,
        Texture2D iceField,
        Texture2D cryogenicField,
        Texture2D volcanicRock,
        Texture2D lavaPlain,
        Texture2D ashPlain,
        Texture2D toxicWasteland,
        Texture2D snowPlain,
        Texture2D tundra,
        Texture2D grassland,
        Texture2D rockyOutcrop,
        Texture2D beach)
    {
        BarrenRock = RequireTexture(barrenRock, nameof(barrenRock));
        Forest = RequireTexture(forest, nameof(forest));
        Wetland = RequireTexture(wetland, nameof(wetland));
        Desert = RequireTexture(desert, nameof(desert));
        IceField = RequireTexture(iceField, nameof(iceField));
        CryogenicField = RequireTexture(cryogenicField, nameof(cryogenicField));
        VolcanicRock = RequireTexture(volcanicRock, nameof(volcanicRock));
        LavaPlain = RequireTexture(lavaPlain, nameof(lavaPlain));
        AshPlain = RequireTexture(ashPlain, nameof(ashPlain));
        ToxicWasteland = RequireTexture(toxicWasteland, nameof(toxicWasteland));
        SnowPlain = RequireTexture(snowPlain, nameof(snowPlain));
        Tundra = RequireTexture(tundra, nameof(tundra));
        Grassland = RequireTexture(grassland, nameof(grassland));
        RockyOutcrop = RequireTexture(rockyOutcrop, nameof(rockyOutcrop));
        Beach = RequireTexture(beach, nameof(beach));
    }

    public Texture2D BarrenRock { get; }

    public Texture2D Forest { get; }

    public Texture2D Wetland { get; }

    public Texture2D Desert { get; }

    public Texture2D IceField { get; }

    public Texture2D CryogenicField { get; }

    public Texture2D VolcanicRock { get; }

    public Texture2D LavaPlain { get; }

    public Texture2D AshPlain { get; }

    public Texture2D ToxicWasteland { get; }

    public Texture2D SnowPlain { get; }

    public Texture2D Tundra { get; }

    public Texture2D Grassland { get; }

    public Texture2D RockyOutcrop { get; }

    public Texture2D Beach { get; }

    public static int ResolveClimateTextureIndex(SurfaceBiome biome) =>
        biome switch
        {
            SurfaceBiome.BarrenRock => 1,
            SurfaceBiome.Forest => 2,
            SurfaceBiome.Wetland => 3,
            SurfaceBiome.Desert => 4,
            SurfaceBiome.IceField => 5,
            SurfaceBiome.CryogenicField => 6,
            SurfaceBiome.VolcanicRock => 7,
            SurfaceBiome.LavaPlain => 8,
            SurfaceBiome.AshPlain => 9,
            SurfaceBiome.ToxicWasteland => 14,
            SurfaceBiome.SnowPlain => 10,
            SurfaceBiome.Tundra => 11,
            SurfaceBiome.Grassland => 12,
            SurfaceBiome.RockyOutcrop => 13,
            SurfaceBiome.Beach => 15,
            _ => 0,
        };

    public static float ResolveClimateBlendStrength(SurfaceLandform landform, SurfaceBiome biome) =>
        ClimateBiomeBlendStrength.Resolve(landform, biome);

    public Texture2D Resolve(SurfaceBiome biome) =>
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
            SurfaceBiome.ToxicWasteland => ToxicWasteland,
            SurfaceBiome.SnowPlain => SnowPlain,
            SurfaceBiome.Tundra => Tundra,
            SurfaceBiome.Grassland => Grassland,
            SurfaceBiome.RockyOutcrop => RockyOutcrop,
            SurfaceBiome.Beach => Beach,
            _ => Grassland,
        };

    private static Texture2D RequireTexture(Texture2D? texture, string name) =>
        texture ?? throw new InvalidOperationException($"Climate ground texture '{name}' is not loaded.");
}
