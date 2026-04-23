using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;

/// <summary>
/// Durability loss for one armour coverage row, produced by <see cref="ArmourResolutionService"/>
/// and applied exactly once by <see cref="CombatOutcomeProcessor"/>.
/// </summary>
public sealed class ArmourDurabilityDelta
{
    public EntityId ArmourItemId { get; init; }

    public EntityId ItemPartId { get; init; }

    public EntityId BodyPartId { get; init; }

    public float DurabilityLoss { get; init; }
}
