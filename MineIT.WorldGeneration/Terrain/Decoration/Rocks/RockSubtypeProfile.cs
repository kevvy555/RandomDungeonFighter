namespace MineIT.WorldGeneration.Terrain.Decoration.Rocks;

/// <summary>
/// Data profile defining the appearance and placement constraints of a specific rock subtype.
/// </summary>
public sealed record RockSubtypeProfile(
    RockSubtype Subtype,
    double MinSizeMeters,
    double MaxSizeMeters,
    double SizeBias,
    RockShapeFamily ShapeFamily,
    double BaseColorRed,
    double BaseColorGreen,
    double BaseColorBlue,
    double MaxDensity,
    double EmbedFraction,
    bool IsCluster);
