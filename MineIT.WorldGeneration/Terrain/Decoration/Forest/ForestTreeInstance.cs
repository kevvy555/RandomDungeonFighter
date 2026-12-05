
namespace MineIT.WorldGeneration.Terrain.Decoration.Forest;

public readonly record struct ForestTreeInstance(
    CubeSphereSurfaceAddress SurfaceAddress,
    double TrunkHeightMeters,
    double TrunkRadiusMeters,
    double CrownRadiusMeters,
    double CrownHeightMeters = 0d,
    Vector3D? ChunkLocalBase = null,
    int PlacementCellX = 0,
    int PlacementCellZ = 0,
    double YawRadians = 0d,
    ForestSubtype Subtype = ForestSubtype.TemperateMixedForest);
