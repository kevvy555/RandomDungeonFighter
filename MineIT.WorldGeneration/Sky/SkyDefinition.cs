namespace MineIT.WorldGeneration.Sky;

/// <summary>
/// Per-planet sky appearance parameters used to generate a procedural skybox cubemap
/// and coordinate distance fog color.
/// </summary>
public sealed record SkyDefinition(
    RgbColor ZenithColor,
    RgbColor HorizonColor,
    RgbColor HazeColor,
    float HazeBandWidth);
