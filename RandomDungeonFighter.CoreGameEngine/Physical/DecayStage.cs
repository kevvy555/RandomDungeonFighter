namespace RandomDungeonFighter.CoreGameEngine.Physical;

/// <summary>
/// Decomposition stage of a creature corpse.
/// Progression: Fresh → Rotten → Skeleton.
/// Timing: Fresh→Rotten = 3 game-days; Rotten→Skeleton = 60 game-days.
/// Advancement is gated behind <see cref="Models.CorpseSettings.CanCorpsesRot"/>.
/// </summary>
public enum DecayStage
{
    /// <summary>Recently dead; body is intact.</summary>
    Fresh = 0,

    /// <summary>Decomposing; soft tissue degraded.</summary>
    Rotten = 1,

    /// <summary>Only bones remain.</summary>
    Skeleton = 2
}
