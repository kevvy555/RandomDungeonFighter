namespace RandomDungeonFighter.CoreGameEngine.Combat.Motion;

/// <summary>
/// Per-phase weapon contact tuning for OBB reach (replaces legacy <c>MeleeSwingSpec</c>).
/// </summary>
public readonly record struct MeleeShapeGeometry(
    double ReachMultiplier,
    float HalfAngleDegrees,
    float ThicknessTiles,
    float MinDistanceTiles);
