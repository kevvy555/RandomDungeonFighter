using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Items.Derived
{
    public sealed record ItemDerivedStats(
        double TotalMass,
        double CenterOfMassX,
        double CenterOfMassY,
        double RotationalInertia,
        int ComplexityScore,
        double HandlingDemand,
        bool IsMagicDependent,
        double DamagePotential,
        double AttackSpeedFactor,
        double EstimatedLifeforceDrainPerHit,
        double EstimatedPassiveDrainPerMinute,
        int InstabilityRiskIndicator,
        double OverallCondition01,
        string ConditionLabel,
        /// <summary>
        /// Weapon reach in tiles. Sum of non-augment part heights in metres, divided by <c>WorldLayoutConstants.DefinitionMetresPerWorldTile</c> (same factor as melee hitboxes).
        /// Used for attack range checks in creature combat.
        /// </summary>
        double WeaponReachTiles = 0.0,
        /// <summary>
        /// Pre-computed damage potential for each part, keyed by <see cref="EntityId"/>.
        /// Used by <see cref="CombatAttackBuilder"/> to resolve per-strike damage
        /// after a contact part has been selected.
        /// </summary>
        IReadOnlyDictionary<EntityId, PartCombatProfile>? DamagePotentialByPart = null);

    /// <summary>
    /// Pre-computed combat profile for a single part within a weapon.
    /// </summary>
    public sealed record PartCombatProfile(
        /// <summary>Raw damage this part contributes when it is the striking contact part.</summary>
        double Damage,
        /// <summary>Surface hardness of this part (StructuralStrength of its material).</summary>
        double SurfaceHardness,
        /// <summary>The damage type this part inflicts.</summary>
        WeaponType DamageType);

    public sealed record EncumbranceDerived(
        double TotalCarriedMass,
        double CarryCapacity,
        double EncumbranceRatio,
        double MovementSpeedMultiplier,
        double StaminaRegenMultiplier,
        double LifeforceRegenMultiplier);
}
