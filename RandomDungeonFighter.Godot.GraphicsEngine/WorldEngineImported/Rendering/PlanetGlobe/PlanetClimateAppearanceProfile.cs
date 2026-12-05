using MineIT.WorldGeneration.Planet.Types;
using MineIT.WorldGeneration.Terrain.Biomes;

namespace MineIT.Godot.GraphicsEngine.Rendering.PlanetGlobe;

public sealed record PlanetClimateAppearanceProfile(
    string BarrenRockTextureUrl,
    string ForestTextureUrl,
    string WetlandTextureUrl,
    string DesertTextureUrl,
    string IceFieldTextureUrl,
    string CryogenicFieldTextureUrl,
    string VolcanicRockTextureUrl,
    string LavaPlainTextureUrl,
    string AshPlainTextureUrl,
    string ToxicWastelandTextureUrl,
    string SnowPlainTextureUrl,
    string TundraTextureUrl,
    string GrasslandTextureUrl,
    string RockyOutcropTextureUrl,
    string BeachTextureUrl)
{
    /// <summary>
    /// Maps a surface biome to its climate ground texture content URL for this profile.
    /// Single source of truth for the biome-to-texture mapping shared by the runtime
    /// splat, the CPU cache, and the overview legend.
    /// </summary>
    public string ResolveTextureUrl(SurfaceBiome biome) =>
        biome switch
        {
            SurfaceBiome.BarrenRock => BarrenRockTextureUrl,
            SurfaceBiome.Forest => ForestTextureUrl,
            SurfaceBiome.Wetland => WetlandTextureUrl,
            SurfaceBiome.Desert => DesertTextureUrl,
            SurfaceBiome.IceField => IceFieldTextureUrl,
            SurfaceBiome.CryogenicField => CryogenicFieldTextureUrl,
            SurfaceBiome.VolcanicRock => VolcanicRockTextureUrl,
            SurfaceBiome.LavaPlain => LavaPlainTextureUrl,
            SurfaceBiome.AshPlain => AshPlainTextureUrl,
            SurfaceBiome.ToxicWasteland => ToxicWastelandTextureUrl,
            SurfaceBiome.SnowPlain => SnowPlainTextureUrl,
            SurfaceBiome.Tundra => TundraTextureUrl,
            SurfaceBiome.Grassland => GrasslandTextureUrl,
            SurfaceBiome.RockyOutcrop => RockyOutcropTextureUrl,
            SurfaceBiome.Beach => BeachTextureUrl,
            _ => GrasslandTextureUrl,
        };

    public static PlanetClimateAppearanceProfile ForPlanetType(PlanetType planetType) =>
        PlanetTypeGameplayMapping.ResolveBranch(planetType) switch
        {
            PlanetGameplayBranch.Cryogenic => CryogenicWorld,
            PlanetGameplayBranch.VolcanicRocky => VolcanicRockyPlanet,
            _ => TemperateWorld,
        };

    public static PlanetClimateAppearanceProfile TemperateWorld { get; } = new(
        BarrenRockTextureUrl: "Textures/Ground/Mountain",
        ForestTextureUrl: "Textures/Ground/ForrestFloor",
        WetlandTextureUrl: "Textures/Ground/Wetland",
        DesertTextureUrl: "Textures/Ground/Sand",
        IceFieldTextureUrl: "Textures/Ground/IcePlains",
        CryogenicFieldTextureUrl: "Textures/Ground/CryogenicField",
        VolcanicRockTextureUrl: "Textures/Ground/VolcanicRock",
        LavaPlainTextureUrl: "Textures/Ground/LavaPlain",
        AshPlainTextureUrl: "Textures/Ground/AshCoveredGround",
        ToxicWastelandTextureUrl: "Textures/Ground/ToxicWasteland",
        SnowPlainTextureUrl: "Textures/Ground/Snow",
        TundraTextureUrl: "Textures/Ground/SnowDustedRock",
        GrasslandTextureUrl: "Textures/Ground/Grassland",
        RockyOutcropTextureUrl: "Textures/Ground/RockyOutcrop",
        BeachTextureUrl: "Textures/Ground/BeachSand");

    public static PlanetClimateAppearanceProfile CryogenicWorld { get; } = new(
        BarrenRockTextureUrl: "Textures/Ground/FrostedGravelRegolith",
        ForestTextureUrl: "Textures/Ground/FrostedGravelRegolith",
        WetlandTextureUrl: "Textures/Ground/FrozenBrineCrust",
        DesertTextureUrl: "Textures/Ground/FrostedGravelRegolith",
        IceFieldTextureUrl: "Textures/Ground/IcePlains",
        CryogenicFieldTextureUrl: "Textures/Ground/FrozenBrineCrust",
        VolcanicRockTextureUrl: "Textures/Ground/FrostedGravelRegolith",
        LavaPlainTextureUrl: "Textures/Ground/FrostedGravelRegolith",
        AshPlainTextureUrl: "Textures/Ground/FrostedGravelRegolith",
        ToxicWastelandTextureUrl: "Textures/Ground/ToxicWasteland",
        SnowPlainTextureUrl: "Textures/Ground/IcePlains",
        TundraTextureUrl: "Textures/Ground/IcePlains",
        GrasslandTextureUrl: "Textures/Ground/FrostedGravelRegolith",
        RockyOutcropTextureUrl: "Textures/Ground/FrostedGravelRegolith",
        BeachTextureUrl: "Textures/Ground/IcePlains");

    public static PlanetClimateAppearanceProfile VolcanicRockyPlanet { get; } = new(
        BarrenRockTextureUrl: "Textures/Ground/DarkBasaltRock",
        ForestTextureUrl: "Textures/Ground/VolcanicRock",
        WetlandTextureUrl: "Textures/Ground/AcidicMineralStainedMudCrust",
        DesertTextureUrl: "Textures/Ground/AshCoveredGround",
        IceFieldTextureUrl: "Textures/Ground/DarkBasaltRock",
        CryogenicFieldTextureUrl: "Textures/Ground/AcidicMineralStainedMudCrust",
        VolcanicRockTextureUrl: "Textures/Ground/VolcanicRock",
        LavaPlainTextureUrl: "Textures/Ground/LavaPlain",
        AshPlainTextureUrl: "Textures/Ground/AshCoveredGround",
        ToxicWastelandTextureUrl: "Textures/Ground/ToxicWasteland",
        SnowPlainTextureUrl: "Textures/Ground/AshCoveredGround",
        TundraTextureUrl: "Textures/Ground/DarkBasaltRock",
        GrasslandTextureUrl: "Textures/Ground/AshCoveredGround",
        RockyOutcropTextureUrl: "Textures/Ground/DarkBasaltRock",
        BeachTextureUrl: "Textures/Ground/AshCoveredGround");
}
