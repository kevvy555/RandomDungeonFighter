using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Physical;

namespace RandomDungeonFighter.CoreGameEngine.Combat;

/// <summary>
/// Manages concurrent death countdown timers on creatures.
/// Multiple vital-organ failures can each produce an independent timer;
/// the shortest active non-paused timer wins — i.e. the creature dies when
/// any timer reaches zero.
/// <para>
/// Brain destruction always produces an instant-death timer
/// (RemainingGameSeconds = 0), so the caller should check
/// <see cref="DeathTimer.IsExpired"/> immediately after
/// <see cref="AddTimer"/> in that case.
/// </para>
/// </summary>
public sealed class DeathTimerService
{
    /// <summary>
    /// Adds a death timer to the creature's active timer list.
    /// Creates <see cref="DeathState"/> if the creature does not already have one.
    /// Timers with <see cref="DeathTimer.IsExpired"/> true are resolved immediately
    /// by the caller; adding them here records the cause for later inspection.
    /// </summary>
    /// <param name="creature">The creature to receive the timer.</param>
    /// <param name="timer">The timer to add.</param>
    public void AddTimer(CreatureEntity creature, DeathTimer timer)
    {
        if (creature.DeathState is null)
            creature.DeathState = new DeathState();

        creature.DeathState.ActiveTimers.Add(timer);
    }

    /// <summary>
    /// Advances all active non-paused timers by <paramref name="deltaGameSeconds"/>.
    /// When any timer expires the creature is killed immediately via
    /// <see cref="KillCreature"/> and remaining timers are cleared.
    /// </summary>
    /// <param name="creature">The creature whose timers should be ticked.</param>
    /// <param name="deltaGameSeconds">Game seconds elapsed since the last tick.</param>
    public void Tick(CreatureEntity creature, double deltaGameSeconds)
    {
        if (creature.DeathState is null)
            return;

        if (creature.DeathState.IsDead)
            return;

        var timers = creature.DeathState.ActiveTimers;
        if (timers.Count == 0)
            return;

        DeathTimer? firstExpired = null;

        foreach (var timer in timers)
        {
            if (timer.IsPaused)
                continue;

            timer.RemainingGameSeconds -= deltaGameSeconds;

            if (timer.IsExpired && firstExpired is null)
                firstExpired = timer;
        }

        if (firstExpired is not null)
            KillCreature(creature, firstExpired.Cause);
    }

    /// <summary>
    /// Pauses all active timers on the creature (e.g. during a cutscene or save).
    /// </summary>
    public void PauseAll(CreatureEntity creature)
    {
        if (creature.DeathState is null)
            return;

        foreach (var timer in creature.DeathState.ActiveTimers)
            timer.IsPaused = true;
    }

    /// <summary>
    /// Resumes all paused timers on the creature.
    /// </summary>
    public void ResumeAll(CreatureEntity creature)
    {
        if (creature.DeathState is null)
            return;

        foreach (var timer in creature.DeathState.ActiveTimers)
            timer.IsPaused = false;
    }

    // ── Private ───────────────────────────────────────────────────────────

    private static void KillCreature(CreatureEntity creature, string cause)
    {
        creature.IsDead = true;

        var state = creature.DeathState ??= new DeathState();
        state.IsDead = true;
        state.CauseOfDeath = cause;
        state.ActiveTimers.Clear();
    }
}
