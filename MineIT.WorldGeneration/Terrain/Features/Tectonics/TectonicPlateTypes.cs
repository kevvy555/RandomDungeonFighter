namespace MineIT.WorldGeneration.Terrain.Features.Tectonics;

public enum MountainForceCategory
{
    Compression,
    Extension,
    Shear,
    Volcanic,
    Hotspot,
}

public enum MountainFormationType
{
    FoldThrustBelt,
    ContinentalCollision,
    IslandArc,
    RiftShoulder,
    VolcanicArc,
    HotspotDome,
    TransformRidge,
}

public sealed record GeologyFormationContext(
    MountainFormationType FormationType,
    MountainForceCategory ForceCategory,
    double OreShapeWeight);

public sealed record TectonicPlateCell(
    int PlateId,
    PlateCrustType CrustType,
    Vector3D CenterDirection,
    Vector3D MotionDirection,
    double AreaWeight = 1d);

public sealed record TectonicPlateBoundarySegment(
    int SegmentId,
    int PlateAId,
    int PlateBId,
    PlateBoundaryKinematics Kinematics,
    double BoundaryStress,
    MountainFormationType FormationType,
    MountainForceCategory ForceCategory,
    GeologyFormationContext GeologyContext,
    Vector3D MidpointDirection,
    Vector3D TangentDirection,
    int SubductingPlateId,
    bool SuppressLandSpines);

public sealed record TectonicHotspotCell(
    int HotspotId,
    int HostPlateId,
    Vector3D Direction,
    double UpliftStress,
    GeologyFormationContext GeologyContext);

public sealed record TectonicBoundarySample(
    double BoundaryStress,
    bool IsConvergent,
    bool IsDivergent,
    double DistanceToBoundaryMeters);

public enum PlateCrustType
{
    Oceanic,
    Continental,
}

public enum PlateBoundaryKinematics
{
    Convergent,
    Divergent,
    Transform,
}
