namespace MineIT.WorldGeneration.Planet.Definition;

public sealed record PlanetSurfaceAppearanceProfile(
    string PlainsTextureUrl,
    string HillsTextureUrl,
    string MountainsTextureUrl,
    string ShorelineTextureUrl,
    string BasinTextureUrl)
{
    public static PlanetSurfaceAppearanceProfile ForPlanetType(PlanetType planetType) =>
        PlanetTypeGameplayMapping.ResolveBranch(planetType) switch
        {
            PlanetGameplayBranch.Cryogenic => CryogenicWorld,
            PlanetGameplayBranch.VolcanicRocky => VolcanicRockyPlanet,
            _ => TemperateWorld,
        };

    public static PlanetSurfaceAppearanceProfile TemperateWorld { get; } = new(
        PlainsTextureUrl: "Textures/Ground/GrassAndRock",
        HillsTextureUrl: "Textures/Ground/Hills",
        MountainsTextureUrl: "Textures/Ground/Mountain",
        ShorelineTextureUrl: "Textures/Ground/Sand",
        BasinTextureUrl: "Textures/Ground/Basin");

    public static PlanetSurfaceAppearanceProfile CryogenicWorld { get; } = new(
        PlainsTextureUrl: "Textures/Ground/IcePlains",
        HillsTextureUrl: "Textures/Ground/FrostedGravelRegolith",
        MountainsTextureUrl: "Textures/Ground/IceMountains",
        ShorelineTextureUrl: "Textures/Ground/CrackedIceSheets",
        BasinTextureUrl: "Textures/Ground/FrozenBrineCrust");

    public static PlanetSurfaceAppearanceProfile VolcanicRockyPlanet { get; } = new(
        PlainsTextureUrl: "Textures/Ground/LavaPlain",
        HillsTextureUrl: "Textures/Ground/VolcanicRock",
        MountainsTextureUrl: "Textures/Ground/DarkBasaltRock",
        ShorelineTextureUrl: "Textures/Ground/AshCoveredGround",
        BasinTextureUrl: "Textures/Ground/AcidicMineralStainedMudCrust");
}
