using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;

namespace RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;

/// <summary>
/// One armour coverage layer on a defender for a hit, with the owning item and material
/// needed to report breaks without mutating equipment during pipeline resolution.
/// </summary>
public sealed class ArmourWornLayer
{
    public EntityId ArmourItemId { get; init; }

    /// <summary>Material of the item part providing this coverage (for scrap / logging).</summary>
    public DefinitionId MaterialId { get; init; }

    /// <summary>Live coverage row on the equipped item instance (read during resolve, mutated only in outcome).</summary>
    public ArmourPartCoverage Coverage { get; init; } = null!;
}
