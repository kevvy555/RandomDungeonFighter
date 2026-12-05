namespace MineIT.WorldGeneration.Terrain.Decoration.Forest;

public static class ForestSubtypeCatalog
{
    private static readonly IReadOnlyDictionary<ForestSubtype, ForestSubtypeProfile> Profiles =
        BuildProfiles().ToDictionary(profile => profile.Subtype);

    public static ForestSubtypeProfile Get(ForestSubtype subtype) =>
        Profiles.TryGetValue(subtype, out var profile)
            ? profile
            : Profiles[ForestSubtype.TemperateMixedForest];

    public static IReadOnlyDictionary<ForestSubtype, ForestSubtypeProfile> All => Profiles;

    private static IEnumerable<ForestSubtypeProfile> BuildProfiles()
    {
        yield return Profile(
            ForestSubtype.TemperateMixedForest,
            12, 30, 3, 9, 0.20, 1.20, 2.0, 9.0, 5, 14,
            ForestCrownStyle.RoundedFaceted,
            trunk: (0.42, 0.28, 0.16),
            crown: (0.22, 0.50, 0.24),
            horizontalScale: 1.05, verticalScale: 1.0, targetOccupancy: 0.60);

        yield return Profile(
            ForestSubtype.DenseOldForest,
            20, 45, 6, 14, 0.35, 1.80, 4.0, 14.0, 8, 18,
            ForestCrownStyle.BroadDome,
            trunk: (0.38, 0.26, 0.14),
            crown: (0.10, 0.34, 0.14),
            horizontalScale: 1.35, verticalScale: 0.95, targetOccupancy: 0.85);

        yield return Profile(
            ForestSubtype.BroadleafForest,
            15, 35, 4, 11, 0.25, 1.50, 3.5, 12.0, 6, 16,
            ForestCrownStyle.BroadDome,
            trunk: (0.40, 0.27, 0.15),
            crown: (0.08, 0.40, 0.12),
            horizontalScale: 1.45, verticalScale: 0.85, targetOccupancy: 0.70);

        yield return Profile(
            ForestSubtype.SmoothCanopyForest,
            20, 40, 6, 12, 0.30, 1.40, 4.0, 13.0, 8, 16,
            ForestCrownStyle.RoundedSmooth,
            trunk: (0.40, 0.27, 0.15),
            crown: (0.20, 0.55, 0.26),
            horizontalScale: 1.25, verticalScale: 0.75, targetOccupancy: 0.60);

        yield return Profile(
            ForestSubtype.LightWoodlandForest,
            10, 25, 3, 8, 0.18, 0.90, 2.0, 8.0, 4, 12,
            ForestCrownStyle.RoundedSmooth,
            trunk: (0.43, 0.29, 0.17),
            crown: (0.45, 0.62, 0.30),
            horizontalScale: 1.0, verticalScale: 1.0, targetOccupancy: 0.25);

        yield return Profile(
            ForestSubtype.TallNeedleleafForest,
            18, 40, 8, 18, 0.20, 1.00, 1.5, 6.0, 6, 14,
            ForestCrownStyle.ConicalNarrow,
            trunk: (0.36, 0.24, 0.14),
            crown: (0.12, 0.36, 0.28),
            horizontalScale: 0.85, verticalScale: 1.25, targetOccupancy: 0.55);

        yield return Profile(
            ForestSubtype.DarkEvergreenForest,
            20, 45, 7, 16, 0.25, 1.30, 2.0, 8.0, 8, 18,
            ForestCrownStyle.Conical,
            trunk: (0.34, 0.22, 0.13),
            crown: (0.05, 0.24, 0.12),
            horizontalScale: 0.95, verticalScale: 1.15, targetOccupancy: 0.75);

        yield return Profile(
            ForestSubtype.YoungRegrowthForest,
            4, 15, 1.5, 5, 0.10, 0.45, 1.0, 5.0, 2, 8,
            ForestCrownStyle.Irregular,
            trunk: (0.44, 0.30, 0.18),
            crown: (0.30, 0.72, 0.28),
            horizontalScale: 0.90, verticalScale: 0.90, targetOccupancy: 0.40);

        yield return Profile(
            ForestSubtype.RiverEdgeForest,
            10, 30, 3, 10, 0.18, 1.10, 2.5, 10.0, 4, 14,
            ForestCrownStyle.BroadDome,
            trunk: (0.40, 0.28, 0.16),
            crown: (0.16, 0.58, 0.22),
            horizontalScale: 1.30, verticalScale: 0.80, targetOccupancy: 0.80);

        yield return Profile(
            ForestSubtype.WetWoodland,
            8, 25, 2.5, 8, 0.15, 0.90, 2.0, 9.0, 3, 12,
            ForestCrownStyle.Irregular,
            trunk: (0.36, 0.30, 0.20),
            crown: (0.18, 0.46, 0.20),
            horizontalScale: 1.10, verticalScale: 0.95, targetOccupancy: 0.65);

        yield return Profile(
            ForestSubtype.OpenWoodland,
            8, 25, 2.5, 9, 0.15, 0.85, 2.5, 10.0, 3, 12,
            ForestCrownStyle.RoundedSmooth,
            trunk: (0.44, 0.30, 0.18),
            crown: (0.34, 0.58, 0.24),
            horizontalScale: 1.20, verticalScale: 0.85, targetOccupancy: 0.20);

        yield return Profile(
            ForestSubtype.AncientGiantForest,
            60, 110, 25, 45, 1.20, 2.00, 8.0, 15.0, 20, 45,
            ForestCrownStyle.BroadDome,
            trunk: (0.34, 0.22, 0.13),
            crown: (0.08, 0.32, 0.18),
            horizontalScale: 1.50, verticalScale: 1.10, targetOccupancy: 0.95);

        yield return Profile(
            ForestSubtype.GiantTemperateRainforest,
            40, 100, 18, 35, 0.90, 1.80, 7.0, 15.0, 15, 40,
            ForestCrownStyle.RoundedSmooth,
            trunk: (0.36, 0.24, 0.14),
            crown: (0.06, 0.30, 0.12),
            horizontalScale: 1.40, verticalScale: 1.05, targetOccupancy: 0.95);

        yield return Profile(
            ForestSubtype.AncientEvergreenGiantForest,
            35, 80, 15, 30, 0.80, 1.60, 6.0, 14.0, 12, 32,
            ForestCrownStyle.Conical,
            trunk: (0.32, 0.21, 0.12),
            crown: (0.05, 0.26, 0.14),
            horizontalScale: 1.25, verticalScale: 1.20, targetOccupancy: 0.90);

        yield return Profile(
            ForestSubtype.TallStraightGiantForest,
            50, 100, 22, 40, 1.00, 1.90, 5.0, 12.0, 18, 38,
            ForestCrownStyle.RoundedSmooth,
            trunk: (0.38, 0.36, 0.30),
            crown: (0.20, 0.38, 0.24),
            horizontalScale: 1.15, verticalScale: 1.15, targetOccupancy: 0.85);

        yield return Profile(
            ForestSubtype.BurntRegrowthForest,
            2, 12, 1.0, 4, 0.08, 0.35, 0.8, 4.0, 1, 6,
            ForestCrownStyle.Irregular,
            trunk: (0.22, 0.16, 0.10),
            crown: (0.28, 0.68, 0.22),
            horizontalScale: 0.85, verticalScale: 0.80, targetOccupancy: 0.15);

        yield return Profile(
            ForestSubtype.DeadDyingForest,
            5, 25, 2, 10, 0.12, 0.80, 1.5, 8.0, 2, 10,
            ForestCrownStyle.Irregular,
            trunk: (0.30, 0.24, 0.18),
            crown: (0.38, 0.34, 0.24),
            horizontalScale: 0.95, verticalScale: 0.70, targetOccupancy: 0.10);

        yield return Profile(
            ForestSubtype.DenseTropicalJungle,
            45, 120, 20, 45, 1.00, 2.20, 7.0, 16.0, 15, 45,
            ForestCrownStyle.BroadDome,
            trunk: (0.36, 0.28, 0.18),
            crown: (0.05, 0.35, 0.15),
            horizontalScale: 1.60, verticalScale: 1.05, targetOccupancy: 1.00);

        yield return Profile(
            ForestSubtype.JungleUnderstory,
            8, 25, 2, 8, 0.20, 0.60, 3.0, 10.0, 4, 15,
            ForestCrownStyle.RoundedFaceted,
            trunk: (0.34, 0.30, 0.22),
            crown: (0.10, 0.45, 0.18),
            horizontalScale: 1.50, verticalScale: 0.90, targetOccupancy: 1.00);

        yield return Profile(
            ForestSubtype.DenseThicket,
            3, 12, 0.5, 3, 0.10, 0.30, 1.5, 6.0, 2, 8,
            ForestCrownStyle.Irregular,
            trunk: (0.38, 0.32, 0.24),
            crown: (0.15, 0.55, 0.20),
            horizontalScale: 1.80, verticalScale: 0.80, targetOccupancy: 0.90);
    }

    private static ForestSubtypeProfile Profile(
        ForestSubtype subtype,
        double minTotal,
        double maxTotal,
        double minTrunkH,
        double maxTrunkH,
        double minTrunkR,
        double maxTrunkR,
        double minCrownR,
        double maxCrownR,
        double minCrownH,
        double maxCrownH,
        ForestCrownStyle crownStyle,
        (double R, double G, double B) trunk,
        (double R, double G, double B) crown,
        double horizontalScale,
        double verticalScale,
        double targetOccupancy) =>
        new(
            subtype,
            minTotal,
            maxTotal,
            minTrunkH,
            maxTrunkH,
            minTrunkR,
            maxTrunkR,
            minCrownR,
            maxCrownR,
            minCrownH,
            maxCrownH,
            horizontalScale,
            verticalScale,
            crownStyle,
            trunk.R,
            trunk.G,
            trunk.B,
            crown.R,
            crown.G,
            crown.B,
            targetOccupancy);
}
