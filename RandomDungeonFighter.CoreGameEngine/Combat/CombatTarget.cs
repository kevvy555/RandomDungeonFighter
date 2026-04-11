using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Combat;

/// <summary>
/// Represents a single attack instance against a creature.
/// One entry per attack — multiple entries for the same creature represent
/// multiple attacks (e.g. dual-wielding, multi-attack).
/// </summary>
public sealed class CombatTarget
{
    /// <summary>The creature being attacked.</summary>
    public CreatureEntity Target { get; init; } = null!;

    /// <summary>The attack definition describing damage, weapon type, etc.</summary>
    public AttackDefinition Attack { get; init; } = null!;

    /// <summary>
    /// Optional aimed strike — forces a specific body part to be hit.
    /// Accuracy penalty from <see cref="BodyPartComponent.AimedStrikePenalty"/>.
    /// Null for unguided attacks.
    /// </summary>
    public BodyPartComponent? ForcedHitLocation { get; init; }
}
