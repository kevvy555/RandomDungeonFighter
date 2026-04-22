using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Combat;

/// <summary>
/// Identifies the origin of a combat interaction for attribution, XP, retaliation, and UI.
/// </summary>
public enum CombatSourceKind
{
    /// <summary>Attack originates from a creature (player or monster).</summary>
    Creature,

    /// <summary>Attack originates from a trap (spike pit, dart trap).</summary>
    Trap,

    /// <summary>Combat-style environmental source (spike pit is combat, not environmental).</summary>
    EnvironmentalCombat
}

/// <summary>
/// Identifies the attacker or source of a combat action.
/// Used for attribution (XP, death screen), retaliation AI, and UI events.
/// <para>
/// Self-inflicted damage: <see cref="AttackerId"/> equals the target's ID.
/// AI self-target guard prevents self-retaliation. No special AI behaviour on self-damage.
/// </para>
/// </summary>
public sealed class CombatSource
{
    /// <summary>What kind of source initiated this combat.</summary>
    public CombatSourceKind Kind { get; init; }

    /// <summary>
    /// Entity ID of the attacker. <see cref="EntityId.New()"/> for traps/environmental.
    /// For self-inflicted damage, equals the target's ID.
    /// </summary>
    public EntityId AttackerId { get; init; }

    /// <summary>
    /// Human-readable name of the attacker for death log and UI.
    /// E.g. "Orc Warrior", "Spike Trap", "Cave-in".
    /// </summary>
    public string AttackerName { get; init; } = string.Empty;

    /// <summary>Creates a creature combat source.</summary>
    public static CombatSource FromCreature(EntityId attackerId, string name) => new()
    {
        Kind = CombatSourceKind.Creature,
        AttackerId = attackerId,
        AttackerName = name
    };

    /// <summary>Creates a trap combat source.</summary>
    public static CombatSource FromTrap(string trapName) => new()
    {
        Kind = CombatSourceKind.Trap,
        AttackerId = EntityId.New(),
        AttackerName = trapName
    };

    /// <summary>Creates an environmental combat source (e.g. spike pit).</summary>
    public static CombatSource FromEnvironmentalCombat(string description) => new()
    {
        Kind = CombatSourceKind.EnvironmentalCombat,
        AttackerId = EntityId.New(),
        AttackerName = description
    };
}
