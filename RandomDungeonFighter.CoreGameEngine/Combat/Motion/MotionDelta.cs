namespace RandomDungeonFighter.CoreGameEngine.Combat.Motion;

/// <summary>
/// Sampled motion state: translations are in tiles along attack-start forward/side axes;
/// <see cref="FacingDeltaRadians"/> is added to the facing at attack start (cumulative within attack).
/// </summary>
public readonly record struct MotionDelta(
    float OffsetForwardTiles,
    float OffsetSideTiles,
    float FacingDeltaRadians);
