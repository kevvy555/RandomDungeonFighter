namespace MineIT.WorldGeneration.Terrain.Decoration.Forest;

public sealed record ForestSubtypeProfile(
    ForestSubtype Subtype,
    double MinTotalHeightMeters,
    double MaxTotalHeightMeters,
    double MinTrunkHeightMeters,
    double MaxTrunkHeightMeters,
    double MinTrunkRadiusMeters,
    double MaxTrunkRadiusMeters,
    double MinCrownRadiusMeters,
    double MaxCrownRadiusMeters,
    double MinCrownHeightMeters,
    double MaxCrownHeightMeters,
    double CrownHorizontalScale,
    double CrownVerticalScale,
    ForestCrownStyle CrownStyle,
    double TrunkColorRed,
    double TrunkColorGreen,
    double TrunkColorBlue,
    double CrownColorRed,
    double CrownColorGreen,
    double CrownColorBlue,
    double TargetOccupancy);
