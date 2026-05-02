namespace RandomDungeonFighter.CoreGameEngine.Combat.Motion;

/// <summary>
/// When hit resolution runs relative to an attack motion phase.
/// </summary>
public enum HitPolicy
{
    None,
    SingleAtPhaseStart,
    SingleAtPhaseMid,
    SingleAtPhaseEnd,
    /// <summary>Every active tick; each defender hit at most once per attack.</summary>
    ContinuousOncePerTarget,
    ContinuousMultiHit
}
