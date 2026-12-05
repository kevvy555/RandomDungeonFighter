using global::Godot;
using MineIT.WorldGeneration.Terrain.Biomes;

namespace MineIT.Godot.GraphicsEngine.Rendering.PlanetGlobe;

/// <summary>
/// Curated diagnostic colours for each <see cref="SurfaceBiome"/> on the planet overview globe.
/// One global palette for all planet types; water is handled separately via
/// <see cref="PlanetGlobeDiagnosticColorPalette.ForWater"/>.
/// </summary>
public static class PlanetGlobeBiomeColorPalette
{
    public static Color ForBiome(SurfaceBiome biome) =>
        biome switch
        {
            SurfaceBiome.BarrenRock => FromHex(0x9E, 0x9E, 0x9E),
            SurfaceBiome.Forest => FromHex(0x2E, 0x7D, 0x32),
            SurfaceBiome.Wetland => FromHex(0x4A, 0x8B, 0x6F),
            SurfaceBiome.Desert => FromHex(0xD4, 0xA5, 0x74),
            SurfaceBiome.IceField => FromHex(0xA8, 0xD8, 0xEA),
            SurfaceBiome.CryogenicField => FromHex(0x5C, 0x6B, 0xC0),
            SurfaceBiome.VolcanicRock => FromHex(0x4A, 0x4A, 0x4A),
            SurfaceBiome.LavaPlain => FromHex(0xE6, 0x39, 0x46),
            SurfaceBiome.AshPlain => FromHex(0x90, 0x90, 0x88),
            SurfaceBiome.SnowPlain => FromHex(0xF0, 0xF4, 0xF8),
            SurfaceBiome.Tundra => FromHex(0x8B, 0x9A, 0x72),
            SurfaceBiome.Grassland => FromHex(0x66, 0xBB, 0x6A),
            SurfaceBiome.RockyOutcrop => FromHex(0xB5, 0x65, 0x1D),
            SurfaceBiome.Beach => FromHex(0xF4, 0xE4, 0xBC),
            SurfaceBiome.ToxicWasteland => FromHex(0xC0, 0xCA, 0x33),
            _ => FromHex(0x60, 0x60, 0x60),
        };

    private static Color FromHex(byte red, byte green, byte blue) =>
        new(red / 255f, green / 255f, blue / 255f);
}
