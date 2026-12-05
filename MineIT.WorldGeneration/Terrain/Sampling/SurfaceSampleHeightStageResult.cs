using MineIT.WorldGeneration.Terrain.Height;

namespace MineIT.WorldGeneration.Terrain.Sampling;

internal readonly record struct SurfaceSampleHeightStageResult(
    double HeightMeters,
    double MacroShelfHeightMeters,
    TerrainNoiseLayerEvaluation Evaluation,
    FeatureMountainContribution FeatureMountains,
    BasinHeightContributionResult BasinContribution);
