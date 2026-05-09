namespace RandomDungeonFighter.CoreGameEngine.Creatures.Persistence.Dto;

/// <summary>
/// Serialisable representation of a <see cref="Combat.DeathTimer"/>
/// for persistence in save-game documents.
/// </summary>
public sealed class DeathTimerDto
{
    /// <summary>Organ type identifier that triggered this timer (e.g. "Heart", "Lung").</summary>
    public string OrganType { get; set; } = string.Empty;

    /// <summary>Cause description stored for display and post-mortem review.</summary>
    public string Cause { get; set; } = string.Empty;

    /// <summary>Remaining game seconds until death at the time the game was saved.</summary>
    public double RemainingGameSeconds { get; set; }

    /// <summary>Whether the timer was paused at save time.</summary>
    public bool IsPaused { get; set; }
}
