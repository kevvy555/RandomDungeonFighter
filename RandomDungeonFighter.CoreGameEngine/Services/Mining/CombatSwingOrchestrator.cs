using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Items.Events;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Magic;
using RandomDungeonFighter.CoreGameEngine.Items.Simulation;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;
namespace RandomDungeonFighter.CoreGameEngine.Services.Mining
{
    /// <summary>
    /// Full per-swing mining orchestrator. Each call to <see cref="ExecuteSwing"/>
    /// runs through the complete weapon-stress pipeline:
    /// 1. Preconditions (weapon usable, handling ratio)
    /// 2. Stamina drain
    /// 3. Swing damage computation
    /// 4. Weapon effects (OnImpact trigger)
    /// 5. Target resistance scaling
    /// 6. Weapon stress from target hardness
    /// 7. Weapon durability wear
    /// 8. Instability change (magic weapons)
    /// 9. Cascade check
    /// 10. Magic passive tick (magic weapons)
    /// 11. Return aggregated result
    /// </summary>
    public sealed class MiningSwingOrchestrator : IMiningSwingOrchestrator
    {
        private readonly IDefinitionStore _defs;
        private readonly IDerivedStatsService _derived;
        private readonly IStaminaService _stamina;
        private readonly IEffectsEngine _effects;
        private readonly IStructuralStressService _stress;
        private readonly IDurabilityService _durability;
        private readonly IInstabilityEngine _instability;
        private readonly IDetachCascadeService _cascade;
        private readonly IMagicCollapseService _magicTick;
        private readonly IImpactResolver _contactResolver;
        private readonly IValidationService _validation;
        private readonly MiningDamageService _combatDamage;
        private readonly EffectsContextBuilder _effectsBuilder;
        private readonly CombatTuning _tuning;

        public MiningSwingOrchestrator(
            IDefinitionStore defs,
            IDerivedStatsService derived,
            IStaminaService stamina,
            IEffectsEngine effects,
            IStructuralStressService stress,
            IDurabilityService durability,
            IInstabilityEngine instability,
            IDetachCascadeService cascade,
            IMagicCollapseService magicTick,
            IImpactResolver contactResolver,
            IValidationService validation,
            MiningDamageService combatDamage,
            EffectsContextBuilder effectsBuilder,
            CombatTuning? tuning = null)
        {
            _defs = defs;
            _derived = derived;
            _stamina = stamina;
            _effects = effects;
            _stress = stress;
            _durability = durability;
            _instability = instability;
            _cascade = cascade;
            _magicTick = magicTick;
            _contactResolver = contactResolver;
            _validation = validation;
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

            // ── Step 1: Precondition checks ────────────────────────────

            if (weapon.LifecycleState == ItemLifecycleState.Broken)
                return Blocked(SwingBlockReason.WeaponBroken, wielder, weapon, events);

            var stats = _derived.ComputeItem(weapon, wielder, _defs);
            var handlingRatio = wielder.Strength / Math.Max(1e-9, stats.HandlingDemand);

            if (handlingRatio < _defs.Limits.MinHandlingRatioToInitiateAttack)
                return Blocked(SwingBlockReason.HandlingTooLow, wielder, weapon, events);

            // ── Step 2: Stamina drain ──────────────────────────────────

            var complexityPenalty = 1.0 + stats.ComplexityScore * _tuning.ComplexityMultiplierScale;
            var handlingPenalty = 1.0 / Math.Max(_tuning.MinHandlingPenaltyCap, handlingRatio);

            // Encumbrance scaling: compute encumbrance from wielder
            var encumbrance = _derived.ComputeEncumbrance(wielder, Enumerable.Empty<ItemInstance>(), _defs);
            var encumbranceScale = 1.0 + encumbrance.EncumbranceRatio * _tuning.EncumbranceCostScale;

            var staminaCost = _tuning.BaseStaminaCostPerSwing * complexityPenalty * handlingPenalty * encumbranceScale;
            staminaCost = Math.Max(staminaCost, _tuning.MinStaminaCostPerSwing);

            // Apply zone-based cost multiplier so fatigued swingers pay proportionally more.
            // No hard block: the swing always proceeds, but over-exertion accumulates ExhaustionDebt.
            var zone = _stamina.GetZone(wielder);
            staminaCost *= _stamina.GetDrainMultiplier(zone);

            _stamina.Drain(wielder, staminaCost);

            // ── Step 3: Compute swing damage ───────────────────────────

            var contactPartId = request.ForcedContactPartId
                ?? _contactResolver.SelectActiveContactPart(weapon, _defs, (int)(tick & 0x7FFFFFFF));
            var rawDamage = _combatDamage.ComputeSwingDamage(
                weapon,
                wielder,
                contactPartId,
                request.InjuryStrengthMultiplier);

            // Scale damage by blood loss — at 50% blood, deal 50% damage
            rawDamage *= wielder.BloodStrengthMultiplier;

            // ── Step 4: Apply weapon effects (OnImpact) ────────────────

            var effectsCtx = _effectsBuilder.Build(
                TriggerType.OnImpact, tick, weapon, wielder, wielder,
                contactPartId, rawDamage, 1.0, 0.0, _defs);
            var effectsResult = _effects.ApplyEffects(effectsCtx, _defs);

            var effectiveDamage = rawDamage + effectsResult.DamageModifierDelta;
            wielder.StaminaCurrent += effectsResult.StaminaDelta;
            wielder.LifeforceCurrent += effectsResult.LifeforceDelta;
            events.AddRange(effectsResult.Events);

            var lifeforceBefore = wielder.LifeforceCurrent;

            // ── Step 5: Apply ore resistance scaling ───────────────────

            // The effective damage here is what gets applied to the voxel HP.
            // The caller (scene) divides by ore resistance for the actual HP reduction.
            // We pass raw effective damage to let the caller decide.

            // ── Step 5b: Snapshot all parts before stress/cascade can remove them ──
            //     Used to produce DroppedPart sprites on the dungeon floor.
            var partSnapshotsBefore = new Dictionary<EntityId, ItemPartComponent>();
            foreach (var (pid, pInst) in weapon.Parts)
                partSnapshotsBefore[pid] = pInst;

            // ── Step 6: Apply weapon stress ────────────────────────────

            var conditionBefore = DurabilityService.ComputeOverallCondition(weapon);

            var validationCtx = new ValidationContext(
                GameMode.PvE, _defs.DefinitionVersion, _defs.Limits, ValidationScope.Runtime);

            var impactRequest = new ImpactRequest(
                AttackerCharacterId: wielder.CharacterId,
                ItemId: weapon.ItemId,
                LifeforceCurrent: wielder.LifeforceCurrent,
                LifeforceMax: wielder.LifeforceMax,
                LifeforceRegenPerSecond: wielder.LifeforceRegenPerSecond,
                StrikeIntensity: 1.0,
                TargetHardnessMultiplier: request.TargetHardness,
                ContactSelectionRoll: (int)(tick & 0x7FFFFFFF),
                IsHeavyStrike: false);

            var stressResult = _stress.ApplyImpact(weapon, impactRequest, _defs, _validation, validationCtx);
            weapon = stressResult.Item;
            events.AddRange(stressResult.Events);

            var detachedParts = new List<EntityId>(stressResult.Resolution.DetachedRootParts);

            // ── Step 7: Apply weapon durability wear ───────────────────

            var wearRequest = new DurabilityWearRequest(
                ContactPartId: contactPartId,
                ImpactSeverity: 1.0,
                TargetHardness: request.TargetHardness,
                ContactSelectionRoll: (int)(tick & 0x7FFFFFFF));

            var wearResult = _durability.ApplyWear(weapon, wearRequest, _defs);
            weapon = wearResult.UpdatedItem;
            events.AddRange(wearResult.Events);

            // ── Step 8: Instability change (magic weapons) ─────────────

            if (weapon.MagicState.IsMagicDependent)
            {
                var instAmount = _tuning.InstabilityPerSwing;
                var instCtx = new InstabilityContext(weapon, contactPartId, instAmount, false);
                var instResult = _instability.Apply(instCtx, _defs);
                weapon = instResult.UpdatedItem;
                events.AddRange(instResult.Events);
            }

            // ── Step 9: Cascade check ──────────────────────────────────

            if (wearResult.PartsBroken.Count > 0 || stressResult.Resolution.JointFailed)
            {
                var cascadeResult = _cascade.Resolve(weapon, _defs, _defs.Limits);
                weapon = cascadeResult.UpdatedItem;
                events.AddRange(cascadeResult.Events);
                detachedParts.AddRange(cascadeResult.DetachedPartRoots);
            }

            // ── Step 10: Magic passive tick (magic weapons) ────────────

            if (weapon.MagicState.IsMagicDependent && weapon.LifecycleState != ItemLifecycleState.Broken)
            {
                var magicRequest = new PassiveMagicTickRequest(DeltaSeconds: 0.0, IsResting: false);
                var magicResult = _magicTick.TickPassiveMagic(weapon, wielder, magicRequest, _defs, _validation, validationCtx);
                weapon = magicResult.Item;
                wielder.LifeforceCurrent -= magicResult.LifeforceDrained;
                events.AddRange(magicResult.Events);
            }

            // ── Step 11: Assemble result ───────────────────────────────

            var conditionAfter = DurabilityService.ComputeOverallCondition(weapon);
            var lifeforceDrained = lifeforceBefore - wielder.LifeforceCurrent;
            var weaponBroken = weapon.LifecycleState == ItemLifecycleState.Broken;

            // Build snapshots for detached parts (they have been removed from weapon.Parts)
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
                PartsDetached: System.Array.Empty<EntityId>(),
                DetachedPartSnapshots: System.Array.Empty<DetachedPartSnapshot>(),
                UpdatedWielder: wielder,
                UpdatedWeapon: weapon,
                Events: events);
        }
    }
}
