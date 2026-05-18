using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Events;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Magic;
using RandomDungeonFighter.CoreGameEngine.Items.Simulation;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;

namespace RandomDungeonFighter.CoreGameEngine.Items.Combat
{
    public sealed record WeaponImpactRequest(
        ItemInstance Weapon,
        ICreatureStats Wielder,
        EntityId ContactPartId,
        double StrikeIntensity,
        double TargetHardness,
        WeaponImpactMode Mode,
        long Tick,
        bool RunMagicPassiveTick = false);

    public sealed record WeaponImpactResult(
        ItemInstance Weapon,
        ICreatureStats Wielder,
        bool JointFailed,
        DurabilityWearResult? WearResult,
        IReadOnlyList<EntityId> DetachedPartRoots,
        IReadOnlyList<IGameEvent> Events);

    /// <summary>
    /// Shared weapon-side path: joint stress, durability wear, instability, cascade.
    /// Durability does not drive joint separation.
    /// </summary>
    public sealed class WeaponImpactPipeline
    {
        private readonly IStructuralStressService _stress;
        private readonly IDurabilityService _durability;
        private readonly IInstabilityEngine _instability;
        private readonly IDetachCascadeService _cascade;
        private readonly IMagicCollapseService? _magicTick;
        private readonly IValidationService _validation;
        private readonly CombatTuning _tuning;

        public WeaponImpactPipeline(
            IStructuralStressService stress,
            IDurabilityService durability,
            IInstabilityEngine instability,
            IDetachCascadeService cascade,
            IValidationService validation,
            IMagicCollapseService? magicTick = null,
            CombatTuning? tuning = null)
        {
            _stress = stress;
            _durability = durability;
            _instability = instability;
            _cascade = cascade;
            _validation = validation;
            _magicTick = magicTick;
            _tuning = tuning ?? CombatTuning.Default;
        }

        public WeaponImpactResult Apply(
            WeaponImpactRequest request,
            IDefinitionStore defs,
            ValidationContext? validationCtx = null)
        {
            var events = new List<IGameEvent>();
            var weapon = request.Weapon;
            var wielder = request.Wielder;
            var detachedRoots = new List<EntityId>();

            var ctx = validationCtx ?? new ValidationContext(
                GameMode.PvE, defs.DefinitionVersion, defs.Limits, ValidationScope.Runtime);

            var impactRequest = new ImpactRequest(
                AttackerCharacterId: wielder.CharacterId,
                ItemId: weapon.ItemId,
                LifeforceCurrent: wielder.LifeforceCurrent,
                LifeforceMax: wielder.LifeforceMax,
                LifeforceRegenPerSecond: wielder.LifeforceRegenPerSecond,
                StrikeIntensity: request.StrikeIntensity,
                TargetHardnessMultiplier: request.TargetHardness,
                ContactSelectionRoll: (int)(request.Tick & 0x7FFFFFFF),
                IsHeavyStrike: request.StrikeIntensity >= 0.8,
                ContactPartId: request.ContactPartId,
                WielderStrength: wielder.Strength,
                ImpactMode: request.Mode);

            var stressResult = _stress.ApplyImpact(weapon, impactRequest, defs, _validation, ctx);
            weapon = stressResult.Item;
            events.AddRange(stressResult.Events);
            detachedRoots.AddRange(stressResult.Resolution.DetachedRootParts);

            var wearRequest = new DurabilityWearRequest(
                ContactPartId: request.ContactPartId,
                ImpactSeverity: request.StrikeIntensity,
                TargetHardness: request.TargetHardness,
                ContactSelectionRoll: (int)(request.Tick & 0x7FFFFFFF));

            var wearResult = _durability.ApplyWear(weapon, wearRequest, defs);
            weapon = wearResult.UpdatedItem;
            events.AddRange(wearResult.Events);

            if (weapon.MagicState.IsMagicDependent)
            {
                var instAmount = request.Mode == WeaponImpactMode.Mining
                    ? _tuning.InstabilityPerSwing
                    : _tuning.InstabilityPerMeleeHit * request.StrikeIntensity;
                var instCtx = new InstabilityContext(weapon, request.ContactPartId, instAmount, false);
                var instResult = _instability.Apply(instCtx, defs);
                weapon = instResult.UpdatedItem;
                events.AddRange(instResult.Events);
            }

            if (stressResult.Resolution.JointFailed)
            {
                var cascadeResult = _cascade.Resolve(weapon, defs, defs.Limits);
                weapon = cascadeResult.UpdatedItem;
                events.AddRange(cascadeResult.Events);
                detachedRoots.AddRange(cascadeResult.DetachedPartRoots);
            }

            if (request.RunMagicPassiveTick
                && _magicTick is not null
                && weapon.MagicState.IsMagicDependent
                && weapon.LifecycleState != ItemLifecycleState.Broken)
            {
                var magicRequest = new PassiveMagicTickRequest(DeltaSeconds: 0.0, IsResting: false);
                var magicResult = _magicTick.TickPassiveMagic(weapon, wielder, magicRequest, defs, _validation, ctx);
                weapon = magicResult.Item;
                wielder.LifeforceCurrent -= magicResult.LifeforceDrained;
                events.AddRange(magicResult.Events);
            }

            return new WeaponImpactResult(
                weapon,
                wielder,
                stressResult.Resolution.JointFailed,
                wearResult,
                detachedRoots,
                events);
        }
    }
}
