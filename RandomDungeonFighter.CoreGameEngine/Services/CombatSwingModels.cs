using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Events;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Services
{
    /// <summary>
    /// Input for a single mining swing against a target.
    /// </summary>
    public sealed record MiningSwingRequest(
        ICreatureStats Wielder,
        ItemInstance Weapon,
        DefinitionId TargetMaterialId,
        double TargetHardness,
        long Tick,
        MeleeImpactContext? Melee = null,
        double InjuryStrengthMultiplier = 1.0)
    {
        /// <summary>Witnessed environmental contact. Melee carries its own
        /// already-accepted contact component.</summary>
        public EntityId? PhysicalContactPartId {get;init;}
    }

    /// <summary>Already accepted and stamina-charged creature contact, with the actual
    /// selected striking component and anatomical damage packet inputs.</summary>
    public sealed record MeleeImpactContext(ICreatureStats Defender,AttackDefinition Attack,EntityId ContactPartId);

    /// <summary>
    /// Reason a mining swing was blocked before resolution.
    /// </summary>
    public enum SwingBlockReason
    {
        None,
        WeaponBroken,
        HandlingTooLow,
        InsufficientStamina,
        InvalidContactPart
    }

    /// <summary>
    /// Snapshot of a part that was detached during a swing, preserving its instance data
    /// after it has been removed from the weapon.
    /// </summary>
    public sealed record DetachedPartSnapshot(
        EntityId PartId,
        ItemPartComponent Part);

    /// <summary>
    /// Full result of a mining swing: damage output, weapon degradation, resource costs, events.
    /// </summary>
    public sealed record MiningSwingResult(
        bool Succeeded,
        SwingBlockReason BlockReason,

        /// <summary>Effective damage after effects and ore resistance.</summary>
        double EffectiveDamage,

        /// <summary>Stamina consumed by this swing.</summary>
        double StaminaCost,

        /// <summary>Lifeforce drained (from magic reinforcement / effects).</summary>
        double LifeforceDrained,

        /// <summary>Weapon overall condition before the swing.</summary>
        double WeaponConditionBefore,

        /// <summary>Weapon overall condition after the swing.</summary>
        double WeaponConditionAfter,

        /// <summary>True if the weapon transitioned to Broken this swing.</summary>
        bool WeaponBroken,

        /// <summary>Part IDs that were detached from the weapon during this swing.</summary>
        IReadOnlyList<EntityId> PartsDetached,

        /// <summary>Snapshots of detached parts (preserving instance data for floor drops).</summary>
        IReadOnlyList<DetachedPartSnapshot> DetachedPartSnapshots,

        /// <summary>Updated wielder after stamina/lifeforce drain.</summary>
        ICreatureStats UpdatedWielder,

        /// <summary>Updated weapon after stress/durability/cascade.</summary>
        ItemInstance UpdatedWeapon,

        /// <summary>All events emitted during this swing.</summary>
        IReadOnlyList<IGameEvent> Events)
    {
        internal bool PhysicalDropsApplied {get;set;}
    }
}
