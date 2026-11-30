using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Items.Combat
{
    public sealed record ImpactRequest(
        EntityId AttackerCharacterId,
        EntityId ItemId,

        // Lifeforce snapshot (host-authoritative in PvP)
        double LifeforceCurrent,
        double LifeforceMax,
        double LifeforceRegenPerSecond,

        // Player-chosen strike intensity (0..1)
        double StrikeIntensity,

        // Target hardness multiplier (flesh low, armor high)
        double TargetHardnessMultiplier,

        // Deterministic contact selection roll (provided by caller)
        int ContactSelectionRoll,
        bool IsHeavyStrike,
        EntityId? ForcedContactPartId = null);

    public sealed record ImpactResolution(
        EntityId ContactPartId,
        double DamagePotential,
        double AppliedImpactStress,
        double JointTolerance,
        bool JointFailed,
        IReadOnlyList<EntityId> DetachedRootParts,
        IReadOnlyList<string> Notes);

    public sealed record StressApplyResult(
        Instances.ItemInstance Item,
        ImpactResolution Resolution,
        IReadOnlyList<Events.IGameEvent> Events,
        double LifeforceDrained = 0.0);
}
