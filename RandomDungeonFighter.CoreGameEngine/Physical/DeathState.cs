using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Combat;

namespace RandomDungeonFighter.CoreGameEngine.Physical;

/// <summary>
/// Captures all state related to a creature's death and subsequent decay.
/// Attached to a <see cref="CreatureEntity"/> when it dies; the creature remains
/// in the world as a corpse — no separate CorpseEntity is created.
/// </summary>
public sealed class DeathState
{
    /// <summary>True when this creature is dead.</summary>
    public bool IsDead { get; set; }

    /// <summary>
    /// Absolute game-time in seconds at which death occurred.
    /// Sourced from <see cref="Services.GameTimeService.TotalGameSeconds"/> at the moment of death.
    /// Use this value — not a elapsed-time counter — so save/load remains correct.
    /// </summary>
    public double DeathGameTime { get; set; }

    /// <summary>Current decay stage of the corpse.</summary>
    public DecayStage Stage { get; set; } = DecayStage.Fresh;

    /// <summary>Facing angle (degrees) at the moment of death, for corpse sprite rendering.</summary>
    public float FacingAngleAtDeath { get; set; }

    /// <summary>Packed ARGB blood colour at time of death, used for death-screen effects.</summary>
    public uint BloodColorPacked { get; set; }

    /// <summary>
    /// Human-readable attribution string for the death screen, obituary, and post-mortem review.
    /// e.g. "Killed by Orc Warrior", "Crushed by falling rock".
    /// </summary>
    public string? CauseOfDeath { get; set; }

    /// <summary>
    /// Death countdown timers currently running on this creature.
    /// Multiple vital organs can each contribute an independent timer;
    /// <see cref="DeathTimerService"/> advances them on each tick and fires death
    /// when any non-paused timer expires.
    /// Empty once the creature is fully dead.
    /// </summary>
    public List<DeathTimer> ActiveTimers { get; set; } = new();

    /// <summary>
    /// Number of corpses stacked at this grid cell (including this one).
    /// Used by the corpse-stack collision logic to determine blocking height.
    /// </summary>
    public int StackHeight { get; set; } = 1;

    /// <summary>
    /// Number of times this corpse has been struck since death.
    /// Used to modulate blood splatter intensity in rendering.
    /// </summary>
    public int HitCount { get; set; }

    public double CorpseIntegrity { get; set; } = 50;
}
