using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Items.Combat
{
    public sealed record ImpactRequest(
        EntityId AttackerCharacterId,
        EntityId ItemId,

        double LifeforceCurrent,
        double LifeforceMax,
        double LifeforceRegenPerSecond,

        double StrikeIntensity,
        double TargetHardnessMultiplier,

        int ContactSelectionRoll,
        bool IsHeavyStrike,

        /// <summary>When set, stress applies to this part's incoming MAJOR joint (skips contact roll).</summary>
        EntityId? ContactPartId = null,

        /// <summary>Wielder strength for mining strike-energy scaling.</summary>
        double WielderStrength = 50.0,

        WeaponImpactMode ImpactMode = WeaponImpactMode.Mining);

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
        IReadOnlyList<Events.IGameEvent> Events);
}
