namespace RandomDungeonFighter.CoreGameEngine.Combat;

/// <summary>
/// Represents a countdown to death triggered by destruction of a vital organ.
/// Multiple timers can run concurrently; the shortest active one wins.
/// </summary>
public sealed class DeathTimer
{
    /// <summary>Organ type that triggered this timer (e.g. "Heart", "Lung").</summary>
    public string OrganType { get; set; } = string.Empty;

    /// <summary>Cause description (e.g. "Heart failure", "Lung collapse").</summary>
    public string Cause { get; set; } = string.Empty;

    /// <summary>
    /// Remaining game seconds until death. Zero or negative means death is immediate.
    /// </summary>
    public double RemainingGameSeconds { get; set; }

    /// <summary>
    /// Whether this timer is currently paused (e.g. during cutscenes or while the game is saved).
    /// Paused timers are not advanced by <see cref="DeathTimerService.Tick"/>.
    /// </summary>
    public bool IsPaused { get; set; }

    /// <summary>True when the timer has expired (creature should die).</summary>
    public bool IsExpired => RemainingGameSeconds <= 0.0;
}

