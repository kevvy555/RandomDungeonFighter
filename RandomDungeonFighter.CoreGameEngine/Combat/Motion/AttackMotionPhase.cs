namespace RandomDungeonFighter.CoreGameEngine.Combat.Motion;

/// <summary>
/// One phase of an attack motion script. Phase durations are fractions of total clip duration (sum to 1).
/// </summary>
public sealed record AttackMotionPhase(
    string PhaseId,
    float DurationFraction,
    MotionDelta MotionStart,
    MotionDelta MotionEnd,
    PostureModifier PostureStart,
    PostureModifier PostureEnd,
    AttackHeightAim HeightAim,
    HitPolicy HitPolicy,
    MeleeSwingShape Shape,
    MeleeShapeGeometry Geometry);
