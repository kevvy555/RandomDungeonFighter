using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Items.Events;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Simulation;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;

namespace RandomDungeonFighter.CoreGameEngine.Services.Mining
{
    /// <summary>
    /// Full per-swing mining orchestrator (stamina, damage, effects, weapon joint stress via <see cref="WeaponImpactPipeline"/>).
    /// </summary>
    public sealed class MiningSwingOrchestrator : IMiningSwingOrchestrator
    {
        private readonly IDefinitionStore _defs;
        private readonly IDerivedStatsService _derived;
        private readonly IStaminaService _stamina;
        private readonly IEffectsEngine _effects;
        private readonly WeaponImpactPipeline _weaponImpact;
        private readonly IWeaponContactSelector _contactSelector;
        private readonly MiningDamageService _combatDamage;
        private readonly EffectsContextBuilder _effectsBuilder;
        private readonly CombatTuning _tuning;

        public MiningSwingOrchestrator(
            IDefinitionStore defs,
            IDerivedStatsService derived,
            IStaminaService stamina,
            IEffectsEngine effects,
            WeaponImpactPipeline weaponImpact,
            IWeaponContactSelector contactSelector,
            MiningDamageService combatDamage,
            EffectsContextBuilder effectsBuilder,
            CombatTuning? tuning = null)
        {
            _defs = defs;
            _derived = derived;
            _stamina = stamina;
            _effects = effects;
            _weaponImpact = weaponImpact;
            _contactSelector = contactSelector;
            _combatDamage = combatDamage;
            _effectsBuilder = effectsBuilder;
            _tuning = tuning ?? CombatTuning.Default;
        }

        public MiningSwingResult ExecuteSwing(MiningSwingRequest request)
        {
            var events = new List<IGameEvent>();
            var wielder = request.Wielder;
            var weapon = request.Weapon;
            var tick = request.Tick;

            if (weapon.LifecycleState == ItemLifecycleState.Broken)
                return Blocked(SwingBlockReason.WeaponBroken, wielder, weapon, events);

            var stats = _derived.ComputeItem(weapon, wielder, _defs);
            var handlingRatio = wielder.Strength / Math.Max(1e-9, stats.HandlingDemand);

            if (handlingRatio < _defs.Limits.MinHandlingRatioToInitiateAttack)
                return Blocked(SwingBlockReason.HandlingTooLow, wielder, weapon, events);

            var complexityPenalty = 1.0 + stats.ComplexityScore * _tuning.ComplexityMultiplierScale;
            var handlingPenalty = 1.0 / Math.Max(_tuning.MinHandlingPenaltyCap, handlingRatio);
            var encumbrance = _derived.ComputeEncumbrance(wielder, Enumerable.Empty<ItemInstance>(), _defs);
            var encumbranceScale = 1.0 + encumbrance.EncumbranceRatio * _tuning.EncumbranceCostScale;

            var staminaCost = _tuning.BaseStaminaCostPerSwing * complexityPenalty * handlingPenalty * encumbranceScale;
            staminaCost = Math.Max(staminaCost, _tuning.MinStaminaCostPerSwing);
            staminaCost *= _stamina.GetDrainMultiplier(_stamina.GetZone(wielder));
            _stamina.Drain(wielder, staminaCost);

            var contactStrategy = request.ForcedContactPartId.HasValue
                ? WeaponContactSelectionStrategy.Forced
                : WeaponContactSelectionStrategy.WeightedRandom;

            var contactPartId = _contactSelector.Select(
                new WeaponContactSelectionRequest(
                    weapon,
                    contactStrategy,
                    (int)(tick & 0x7FFFFFFF),
                    request.ForcedContactPartId),
                _defs);

            var rawDamage = _combatDamage.ComputeSwingDamage(
                weapon, wielder, contactPartId, request.InjuryStrengthMultiplier);
            rawDamage *= wielder.BloodStrengthMultiplier;

            var effectsCtx = _effectsBuilder.Build(
                TriggerType.OnImpact, tick, weapon, wielder, wielder,
                contactPartId, rawDamage, 1.0, 0.0, _defs);
            var effectsResult = _effects.ApplyEffects(effectsCtx, _defs);

            var effectiveDamage = rawDamage + effectsResult.DamageModifierDelta;
            wielder.StaminaCurrent += effectsResult.StaminaDelta;
            wielder.LifeforceCurrent += effectsResult.LifeforceDelta;
            events.AddRange(effectsResult.Events);

            var lifeforceBefore = wielder.LifeforceCurrent;

            var partSnapshotsBefore = new Dictionary<EntityId, ItemPartComponent>();
            foreach (var (pid, pInst) in weapon.Parts)
                partSnapshotsBefore[pid] = pInst;

            var conditionBefore = DurabilityService.ComputeOverallCondition(weapon);

            var validationCtx = new ValidationContext(
                GameMode.PvE, _defs.DefinitionVersion, _defs.Limits, ValidationScope.Runtime);

            var impactResult = _weaponImpact.Apply(
                new WeaponImpactRequest(
                    weapon,
                    wielder,
                    contactPartId,
                    StrikeIntensity: 1.0,
                    TargetHardness: request.TargetHardness,
                    Mode: WeaponImpactMode.Mining,
                    Tick: tick,
                    RunMagicPassiveTick: true),
                _defs,
                validationCtx);

            weapon = impactResult.Weapon;
            wielder = impactResult.Wielder;
            events.AddRange(impactResult.Events);

            var detachedParts = new List<EntityId>(impactResult.DetachedPartRoots);

            var conditionAfter = DurabilityService.ComputeOverallCondition(weapon);
            var lifeforceDrained = lifeforceBefore - wielder.LifeforceCurrent;
            var weaponBroken = weapon.LifecycleState == ItemLifecycleState.Broken;

            var detachedSnapshots = new List<DetachedPartSnapshot>();
            foreach (var dpId in detachedParts)
            {
                if (partSnapshotsBefore.TryGetValue(dpId, out var snap))
                    detachedSnapshots.Add(new DetachedPartSnapshot(dpId, snap));
            }

            return new MiningSwingResult(
                Succeeded: true,
                BlockReason: SwingBlockReason.None,
                EffectiveDamage: Math.Max(0.0, effectiveDamage),
                StaminaCost: staminaCost,
                LifeforceDrained: Math.Max(0.0, lifeforceDrained),
                WeaponConditionBefore: conditionBefore,
                WeaponConditionAfter: conditionAfter,
                WeaponBroken: weaponBroken,
                PartsDetached: detachedParts,
                DetachedPartSnapshots: detachedSnapshots,
                UpdatedWielder: wielder,
                UpdatedWeapon: weapon,
                Events: events);
        }

        private static MiningSwingResult Blocked(
            SwingBlockReason reason,
            ICreatureStats wielder,
            ItemInstance weapon,
            List<IGameEvent> events)
        {
            return new MiningSwingResult(
                Succeeded: false,
                BlockReason: reason,
                EffectiveDamage: 0.0,
                StaminaCost: 0.0,
                LifeforceDrained: 0.0,
                WeaponConditionBefore: DurabilityService.ComputeOverallCondition(weapon),
                WeaponConditionAfter: DurabilityService.ComputeOverallCondition(weapon),
                WeaponBroken: weapon.LifecycleState == ItemLifecycleState.Broken,
                PartsDetached: Array.Empty<EntityId>(),
                DetachedPartSnapshots: Array.Empty<DetachedPartSnapshot>(),
                UpdatedWielder: wielder,
                UpdatedWeapon: weapon,
                Events: events);
        }
    }
}
