using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Combat;

/// <summary>
/// Records an organ destroyed during severance cascade.
/// Used by <see cref="SeveranceReport"/> to track consequences.
/// </summary>
public sealed class OrganDestroyedEntry
{
    /// <summary>The organ body part that was destroyed.</summary>
    public BodyPartComponent Organ { get; init; } = null!;

    /// <summary>Organ type identifier (e.g. "Heart", "Brain").</summary>
    public string OrganType { get; init; } = string.Empty;

    /// <summary>Whether destruction of this organ causes instant death.</summary>
    public bool TriggersInstantDeath { get; init; }

    /// <summary>
    /// Seconds until death from this organ's destruction.
    /// Null for non-vital organs or instant-death organs.
    /// </summary>
    public double? DeathTimerSeconds { get; init; }
}
