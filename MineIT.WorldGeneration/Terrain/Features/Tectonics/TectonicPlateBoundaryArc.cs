namespace MineIT.WorldGeneration.Terrain.Features.Tectonics;

public sealed record TectonicPlateBoundaryArc(
    int ArcId,
    int PlateAId,
    int PlateBId,
    PlateBoundaryKinematics Kinematics,
    MountainFormationType FormationType,
    double BoundaryStress,
    bool SuppressLandSpines,
    IReadOnlyList<Vector3D> EdgeDirections,
    IReadOnlyList<Vector3D> TangentDirections,
    double ArcLengthMeters);
