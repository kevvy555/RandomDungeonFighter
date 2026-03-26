using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Events;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;

namespace RandomDungeonFighter.CoreGameEngine.Items.Combat
{
    public sealed record DurabilityWearRequest(
        EntityId ContactPartId,
        double ImpactSeverity,
        double TargetHardness,
        int ContactSelectionRoll);

    public sealed record PartConditionChange(
        EntityId PartId,
        double Before,
        double After,
        string ConditionLabel);

    public sealed record DurabilityWearResult(
        ItemInstance UpdatedItem,
        IReadOnlyList<EntityId> PartsReachingThreshold,
        IReadOnlyList<EntityId> PartsBroken,
        double OverallConditionBefore,
        double OverallConditionAfter,
        IReadOnlyList<PartConditionChange> PartChanges,
        IReadOnlyList<IGameEvent> Events);
}
