using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;

/// <summary>
/// Records an armour part that was broken during damage resolution.
/// Does NOT create scrap — that is <see cref="CombatOutcomeProcessor"/>'s responsibility.
/// </summary>
public sealed class ArmourBreakEntry
{
    /// <summary>Entity ID of the broken armour part.</summary>
    public EntityId BrokenPartId { get; init; }

    /// <summary>Entity ID of the armour item the broken part belongs to.</summary>
    public EntityId ArmourItemId { get; init; }

    /// <summary>Material identifier of the broken armour part.</summary>
    public Guid MaterialId { get; init; }

    /// <summary>Body parts now exposed by this armour break.</summary>
    public List<EntityId> ExposedBodyParts { get; init; } = new();
}
