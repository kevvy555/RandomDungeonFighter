using RandomDungeonFighter.CoreGameEngine.Combat.Motion;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Combat;

/// <summary>
/// Describes a body-part-driven melee attack when no weapon is equipped (fist, kick, headbutt, etc.).
/// </summary>
public readonly struct NaturalMeleeAttackDescriptor
{
    public BodyPartType AttackingPart { get; init; }
    public AttackId AttackId { get; init; }
}
