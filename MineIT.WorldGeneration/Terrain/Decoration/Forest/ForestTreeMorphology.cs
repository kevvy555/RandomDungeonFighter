namespace MineIT.WorldGeneration.Terrain.Decoration.Forest;

public readonly record struct ForestTreeMorphology(
    double TrunkHeightMeters,
    double TrunkRadiusMeters,
    double CrownRadiusMeters,
    double CrownHeightMeters,
    double YawRadians);
