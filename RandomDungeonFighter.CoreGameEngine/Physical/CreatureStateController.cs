using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Physical;

/// <summary>
/// State discriminator for creature state controllers.
/// Player and monster share the same controller infrastructure but use different state sets.
/// </summary>
public enum CreatureStateKind
{
    /// <summary>Player-controlled creature.</summary>
    Player,

    /// <summary>AI-controlled creature (monster).</summary>
    Monster
}

/// <summary>
/// Player-specific state modes.
/// </summary>
public enum PlayerState
{
    Normal,
    Mapping,
    Crafting
}

/// <summary>
/// Holds current AI/player state for a creature. Used by both monsters (AI-driven)
/// and players (mode-driven). Composition on <see cref="CreatureEntity"/> — nullable
/// for simple creatures with no complex behaviour.
/// </summary>
public sealed class CreatureStateController
{
    /// <summary>Whether this is a player or monster controller.</summary>
    public CreatureStateKind ControllerKind { get; init; } = CreatureStateKind.Monster;

    // ── Monster AI State ────────────────────────────────────────────
    /// <summary>Current AI behavioural mode.</summary>
    public AiBehavior Behavior { get; set; } = AiBehavior.Idle;

    /// <summary>Simulation tier based on distance from player.</summary>
    public SimulationTier Tier { get; set; } = SimulationTier.Dormant;

    /// <summary>Once activated (entered Full tier), stays Full until death or level exit.</summary>
    public bool EverActivated { get; set; }

    /// <summary>Cooldown timer remaining before the creature can attack again (seconds).</summary>
    public float AttackCooldownRemaining { get; set; }

    /// <summary>Remaining time for the visual weapon swing animation (seconds).</summary>
    public float SwingTimer { get; set; }

    /// <summary>Total duration of the current swing animation (seconds).</summary>
    public float SwingDuration { get; set; }

    /// <summary>Time since death in seconds (used for corpse fade / cleanup).</summary>
    public float TimeSinceDeath { get; set; }

    /// <summary>Distance accumulator for footstep sound triggering (tiles).</summary>
    public float FootstepAccum { get; set; }

    /// <summary>Timer for the current AI state (chase timeout, search duration, etc.).</summary>
    public float StateTimer { get; set; }

    /// <summary>
    /// Set to true when the creature takes damage. Checked by CombatRecovery
    /// to interrupt retreat and re-engage the attacker immediately.
    /// </summary>
    public bool WasRecentlyHit { get; set; }

    // ── Pathfinding ─────────────────────────────────────────────────
    /// <summary>Current path the creature is following (tile coordinates).</summary>
    public (int X, int Y)[]? CurrentPath { get; set; }

    /// <summary>Index into <see cref="CurrentPath"/> for the next waypoint.</summary>
    public int PathIndex { get; set; }

    /// <summary>Last known position of the chase target (for investigating after losing sight).</summary>
    public (float X, float Y)? LastKnownTargetPos { get; set; }

    // ── Spawn Context ───────────────────────────────────────────────
    /// <summary>Center X of the room this creature was spawned in (for room-bound wandering).</summary>
    public float OriginRoomCenterX { get; set; }

    /// <summary>Center Y of the room this creature was spawned in (for room-bound wandering).</summary>
    public float OriginRoomCenterY { get; set; }

    /// <summary>Radius of the origin room in tiles (for room-bound wandering).</summary>
    public int OriginRoomRadius { get; set; }

    /// <summary>True if this creature was spawned in a corridor rather than a room.</summary>
    public bool IsCorridorSpawn { get; set; }

    /// <summary>
    /// Key item ID carried by this creature (null if none). When the creature dies,
    /// this transfers to its corpse.
    /// </summary>
    public EntityId? CarriedKeyId { get; set; }

    // ── Player State ────────────────────────────────────────────────
    /// <summary>Current player mode (only used when <see cref="ControllerKind"/> is Player).</summary>
    public PlayerState PlayerMode { get; set; } = PlayerState.Normal;
}
