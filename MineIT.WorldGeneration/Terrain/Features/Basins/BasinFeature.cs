
namespace MineIT.WorldGeneration.Terrain.Features.Basins;

public sealed record BasinFeature(
    long FeatureId,
    BasinFeatureKind Kind,
    CubeSphereFaceId Face,
    double CenterLocalXMeters,
    double CenterLocalZMeters,
    double MajorRadiusMeters,
    double MinorRadiusMeters,
    double RotationRadians,
    double MaxDepthMeters,
    double RimHeightMeters,
    double ShelfWidthFraction,
    double FloorFlatness,
    double IrregularityStrength,
    double IrregularityWavelengthMeters,
    int Seed);
