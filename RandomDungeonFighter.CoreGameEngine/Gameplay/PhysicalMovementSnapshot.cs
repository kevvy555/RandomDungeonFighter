using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

/// <summary>In-memory state for the continuous physical path, with position in the universal grid.
/// Disk persistence is mapped by the save migration; legacy snapshot fields remain readable.</summary>
public sealed record PhysicalMovementSnapshot(
    SpatialCoordinate Position,PhysicalMovementContext Context,Guid? BodyId,
    double VelocityX,double VelocityY,double VelocityZ,float FacingAngle,double ReentryGraceSeconds)
{
    public float FallSpeed {get;init;}
    public float? MetresPerTile {get;init;}
    public PhysicalJumpSnapshot? Jump {get;init;}
}

public sealed record PhysicalJumpSnapshot(float Elapsed,float Duration,float Height,float Facing,InputState Input)
{
    // Optional for compatibility with the original prescribed-arc saves.
    public float? UpwardSpeed {get;init;}
    public float? HorizontalSpeed {get;init;}
}
