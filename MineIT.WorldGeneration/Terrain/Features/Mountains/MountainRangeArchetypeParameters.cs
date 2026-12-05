
namespace MineIT.WorldGeneration.Terrain.Features.Mountains;

internal readonly record struct ArchetypeMountainParameters(
    double CandidateMultiplier,
    int MinCandidatesPerRegion,
    int MaxPlacementAttemptsPerCandidate,
    double OverlapBlend,
    double MaxSecondaryFraction,
    double FalloffPowerMin,
    double FalloffPowerMax,
    double RidgeSharpnessMin,
    double RidgeSharpnessMax,
    double FoothillWidthScaleMin,
    double FoothillWidthScaleMax,
    double PeakDensityMin,
    double PeakDensityMax,
    double CurvatureAmplitudeMin,
    double CurvatureAmplitudeMax,
    double MountainClusterTierWeight,
    double SmallRangeTierWeight,
    double MountainProvinceTierWeight,
    double LargeRangeTierWeight,
    double MegaBeltTierWeight);

internal static class MountainRangeArchetypeParameters
{
    public static ArchetypeMountainParameters Get(PlanetDefinition planet) =>
        PlanetTypeGameplayMapping.ResolveBranch(planet.PlanetType) switch
        {
            PlanetGameplayBranch.VolcanicRocky => new ArchetypeMountainParameters(
                CandidateMultiplier: 14d,
                MinCandidatesPerRegion: 2,
                MaxPlacementAttemptsPerCandidate: 4,
                OverlapBlend: 0.45d,
                MaxSecondaryFraction: 0.60d,
                FalloffPowerMin: 2.2d,
                FalloffPowerMax: 3.0d,
                RidgeSharpnessMin: 2.8d,
                RidgeSharpnessMax: 3.6d,
                FoothillWidthScaleMin: 0.8d,
                FoothillWidthScaleMax: 1.4d,
                PeakDensityMin: 0.85d,
                PeakDensityMax: 1.15d,
                CurvatureAmplitudeMin: 800d,
                CurvatureAmplitudeMax: 2_200d,
                MountainClusterTierWeight: 0.18d,
                SmallRangeTierWeight: 0.28d,
                MountainProvinceTierWeight: 0.28d,
                LargeRangeTierWeight: 0.18d,
                MegaBeltTierWeight: 0.08d),
            PlanetGameplayBranch.Cryogenic => new ArchetypeMountainParameters(
                CandidateMultiplier: 9d,
                MinCandidatesPerRegion: 1,
                MaxPlacementAttemptsPerCandidate: 3,
                OverlapBlend: 0.20d,
                MaxSecondaryFraction: 0.35d,
                FalloffPowerMin: 1.2d,
                FalloffPowerMax: 1.7d,
                RidgeSharpnessMin: 1.4d,
                RidgeSharpnessMax: 2.0d,
                FoothillWidthScaleMin: 2.0d,
                FoothillWidthScaleMax: 3.5d,
                PeakDensityMin: 0.40d,
                PeakDensityMax: 0.70d,
                CurvatureAmplitudeMin: 150d,
                CurvatureAmplitudeMax: 600d,
                MountainClusterTierWeight: 0.35d,
                SmallRangeTierWeight: 0.35d,
                MountainProvinceTierWeight: 0.22d,
                LargeRangeTierWeight: 0.06d,
                MegaBeltTierWeight: 0.02d),
            _ => new ArchetypeMountainParameters(
                CandidateMultiplier: 15d,
                MinCandidatesPerRegion: 2,
                MaxPlacementAttemptsPerCandidate: 5,
                OverlapBlend: 0.32d,
                MaxSecondaryFraction: 0.50d,
                FalloffPowerMin: 1.8d,
                FalloffPowerMax: 2.4d,
                RidgeSharpnessMin: 1.6d,
                RidgeSharpnessMax: 2.2d,
                FoothillWidthScaleMin: 1.2d,
                FoothillWidthScaleMax: 2.0d,
                PeakDensityMin: 0.65d,
                PeakDensityMax: 0.95d,
                CurvatureAmplitudeMin: 400d,
                CurvatureAmplitudeMax: 1_200d,
                MountainClusterTierWeight: 0.22d,
                SmallRangeTierWeight: 0.30d,
                MountainProvinceTierWeight: 0.26d,
                LargeRangeTierWeight: 0.15d,
                MegaBeltTierWeight: 0.07d),
        };

    public static double ResolveMountainLandFraction(PlanetDefinition planet)
    {
        var strength = planet.GenerationProfile.Elevation.MountainStrength;
        return PlanetTypeGameplayMapping.ResolveBranch(planet.PlanetType) switch
        {
            PlanetGameplayBranch.VolcanicRocky => Lerp(0.20d, 0.26d, strength),
            PlanetGameplayBranch.Cryogenic => Lerp(0.12d, 0.14d, strength),
            _ => Lerp(0.17d, 0.20d, strength),
        };
    }

    private static double Lerp(double min, double max, float t) =>
        min + ((max - min) * Math.Clamp(t, 0f, 1f));
}
