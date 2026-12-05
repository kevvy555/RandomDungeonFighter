namespace MineIT.WorldGeneration.Terrain.Sampling;

/// <summary>
/// Cached height and climate stages for grid slope bake + reclassification.
/// </summary>
internal readonly record struct SurfaceGridCellSampleStages(
    SurfaceSampleCoordinates Coordinates,
    SurfaceSampleHeightStageResult Height,
    SurfaceSampleHydrologyClimateStageResult Climate);
