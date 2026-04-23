using System.Collections.Generic;

namespace RandomDungeonFighter.CoreGameEngine.Combat;

/// <summary>
/// Outcome of a single <see cref="CriticalInjuryService.CheckDeathConditions"/> call.
/// </summary>
public sealed class CriticalInjuryResult
{
    /// <summary>Death timers started during this evaluation (not pre-existing timers).</summary>
    public IReadOnlyList<DeathTimer> DeathTimersStarted { get; init; } =
        System.Array.Empty<DeathTimer>();
}
