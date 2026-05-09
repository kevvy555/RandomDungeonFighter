using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Items.Events;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;

namespace RandomDungeonFighter.CoreGameEngine.Items.Simulation
{
    /// <summary>
    /// 12-step combat resolution pipeline that orchestrates all sub-services.
    /// Handles both character-vs-character and universal (IDamageable) attacks.
    /// All steps are deterministic given the same inputs.
    /// </summary>
    public sealed class CombatResolutionService : ICombatResolutionService
    {
        private readonly IDerivedStatsService _derived;
        private readonly IImpactResolver _contactResolver;
        private readonly IEffectsEngine _effects;
        private readonly IStressSolver _stressSolver;
        private readonly IMagicFlowSolver _magicFlow;
        private readonly IDurabilityService _durability;
        private readonly IInstabilityEngine _instability;
        private readonly IDetachCascadeService _cascade;
        private readonly IStaminaService _stamina;
        private readonly EffectsContextBuilder _effectsBuilder;

        public CombatResolutionService(
            IDerivedStatsService derived,
            IImpactResolver contactResolver,
            IEffectsEngine effects,
            IStressSolver stressSolver,
            IMagicFlowSolver magicFlow,
            IDurabilityService durability,
            IInstabilityEngine instability,
            IDetachCascadeService cascade,
            IStaminaService stamina,
            EffectsContextBuilder effectsBuilder)
        {
            _derived = derived;
            _contactResolver = contactResolver;
            _effects = effects;
            _stressSolver = stressSolver;
            _magicFlow = magicFlow;
            _durability = durability;
            _instability = instability;
            _cascade = cascade;
            _stamina = stamina;
            _effectsBuilder = effectsBuilder;
        }

        // ── Character-vs-Character (original pathway) ──────────────────

        public AttackResult ResolveAttack(AttackContext ctx, IDefinitionStore defs, IValidationService validation)
        {
            var events = new List<IGameEvent>();
            var attacker = ctx.Attacker;
            var defender = ctx.Defender;
            var weapon = ctx.AttackerWeapon;
            var defenderArmor = ctx.DefenderArmor?.ToList() ?? new List<ItemInstance>();

            // Step 1: Validate preconditions
            var derived = _derived.ComputeItem(weapon, attacker, defs);
            var handlingRatio = attacker.Strength / Math.Max(1e-9, derived.HandlingDemand);

            if (weapon.LifecycleState == ItemLifecycleState.Broken)
            {
                events.Add(new GameEvent(ctx.Tick, "ATTACK_BLOCKED", new Dictionary<string, string>
                {
                    ["reason"] = "weapon_broken"
                }));
                return BlockedResult(ctx, events);
            }

            if (handlingRatio < defs.Limits.MinHandlingRatioToInitiateAttack)
            {
                events.Add(new GameEvent(ctx.Tick, "ATTACK_BLOCKED", new Dictionary<string, string>
                {
                    ["reason"] = "handling_too_low",
                    ["ratio"] = handlingRatio.ToString("F3")
                }));
                return BlockedResult(ctx, events);
            }

            // Step 2: Consume stamina
            var staminaCost = ComputeStaminaCost(derived, handlingRatio);
            if (!_stamina.CanAfford(attacker, staminaCost))
            {
                events.Add(new GameEvent(ctx.Tick, "ATTACK_BLOCKED", new Dictionary<string, string>
                {
                    ["reason"] = "insufficient_stamina",
                    ["cost"] = staminaCost.ToString("F2"),
                    ["available"] = attacker.StaminaCurrent.ToString("F2")
                }));
                return BlockedResult(ctx, events);
            }
            _stamina.Drain(attacker, staminaCost);

            // Step 3: Select active contact point
            var contactPartId = ctx.HostRandomness != null
                ? ctx.HostRandomness.SelectedContactPartId
                : _contactResolver.SelectActiveContactPart(weapon, defs, (int)(ctx.Tick & 0x7FFFFFFF));

            // Step 4: Compute base physical damage
            var baseDamage = derived.DamagePotential;

            // Step 5: Apply strike intensity scaling
            var physicalDamage = baseDamage * Math.Max(0.1, ctx.StrikeIntensity);

            // Step 6: Apply magical amplification
            var amplification = 0.0;
            if (weapon.MagicState.IsMagicDependent)
            {
                var magicCtx = new MagicFlowContext(weapon, attacker, 0.0, false);
                var magicResult = _magicFlow.ApplyReinforcement(magicCtx, defs);
                attacker = magicResult.UpdatedWielder;
                weapon = magicResult.UpdatedItem;
                events.AddRange(magicResult.Events);
            }

            // Step 7: Apply weapon effects
            var effectsCtx = _effectsBuilder.Build(
                TriggerType.OnImpact, ctx.Tick, weapon, attacker, defender,
                contactPartId, physicalDamage, ctx.StrikeIntensity, amplification, defs);
            var effectsResult = _effects.ApplyEffects(effectsCtx, defs);
            var effectsDamage = effectsResult.DamageModifierDelta;
            attacker.StaminaCurrent += effectsResult.StaminaDelta;
            attacker.LifeforceCurrent += effectsResult.LifeforceDelta;
            events.AddRange(effectsResult.Events);

            // Step 8: Resolve target damage
            var totalDamage = physicalDamage + amplification + effectsDamage;
            var targetHardness = defender.Strength; // Character hardness from Strength
            var healthBefore = defender.LifeforceCurrent;
            // Apply damage to defender health
            var dealt = Math.Min(Math.Max(0.0, totalDamage), defender.LifeforceCurrent);
            defender.LifeforceCurrent -= dealt;
            var defeated = defender.LifeforceCurrent <= 0.0;

            events.Add(new GameEvent(ctx.Tick, "DAMAGE_DEALT", new Dictionary<string, string>
            {
                ["physical"] = physicalDamage.ToString("F2"),
                ["effects"] = effectsDamage.ToString("F2"),
                ["total"] = totalDamage.ToString("F2"),
                ["dealt"] = dealt.ToString("F2"),
                ["defeated"] = defeated.ToString()
            }));

            // Steps 9–12: Weapon-side resolution
            weapon = ResolveWeaponSide(weapon, attacker, contactPartId, ctx.StrikeIntensity,
                targetHardness, ctx.Tick, defs, events);

            var damage = new DamageBreakdown(physicalDamage, amplification, effectsDamage, totalDamage);

            return new AttackResult(
                Damage: damage,
                StatusAppliedOrUpdated: effectsResult.StatusChanges,
                Events: events,
                UpdatedAttacker: attacker,
                UpdatedDefender: defender,
                UpdatedWeapon: weapon,
                UpdatedDefenderArmor: defenderArmor,
                DefenderDefeated: defeated);
        }

        // ── Universal target pathway ───────────────────────────────────

        public UniversalAttackResult ResolveUniversalAttack(UniversalAttackContext ctx, IDefinitionStore defs)
        {
            var events = new List<IGameEvent>();
            var attacker = ctx.Attacker;
            var weapon = ctx.AttackerWeapon;
            var target = ctx.Target;

            // Step 1: Validate preconditions
            var derived = _derived.ComputeItem(weapon, attacker, defs);
            var handlingRatio = attacker.Strength / Math.Max(1e-9, derived.HandlingDemand);

            if (weapon.LifecycleState == ItemLifecycleState.Broken)
            {
                events.Add(new GameEvent(ctx.Tick, "ATTACK_BLOCKED", new Dictionary<string, string>
                {
                    ["reason"] = "weapon_broken"
                }));
                return new UniversalAttackResult(ZeroDamage, events, attacker, weapon, false);
            }

            if (handlingRatio < defs.Limits.MinHandlingRatioToInitiateAttack)
            {
                events.Add(new GameEvent(ctx.Tick, "ATTACK_BLOCKED", new Dictionary<string, string>
                {
                    ["reason"] = "handling_too_low",
                    ["ratio"] = handlingRatio.ToString("F3")
                }));
                return new UniversalAttackResult(ZeroDamage, events, attacker, weapon, false);
            }

            if (!target.IsTargetable)
            {
                events.Add(new GameEvent(ctx.Tick, "ATTACK_BLOCKED", new Dictionary<string, string>
                {
                    ["reason"] = "target_not_targetable"
                }));
                return new UniversalAttackResult(ZeroDamage, events, attacker, weapon, false);
            }

            // Step 2: Consume stamina
            var staminaCost = ComputeStaminaCost(derived, handlingRatio);
            if (!_stamina.CanAfford(attacker, staminaCost))
            {
                events.Add(new GameEvent(ctx.Tick, "ATTACK_BLOCKED", new Dictionary<string, string>
                {
                    ["reason"] = "insufficient_stamina",
                    ["cost"] = staminaCost.ToString("F2"),
                    ["available"] = attacker.StaminaCurrent.ToString("F2")
                }));
                return new UniversalAttackResult(ZeroDamage, events, attacker, weapon, false);
            }
            _stamina.Drain(attacker, staminaCost);

            // Step 3: Select active contact point
            var contactPartId = ctx.HostRandomness != null
                ? ctx.HostRandomness.SelectedContactPartId
                : _contactResolver.SelectActiveContactPart(weapon, defs, (int)(ctx.Tick & 0x7FFFFFFF));

            // Step 4: Compute base physical damage
            var baseDamage = derived.DamagePotential;

            // Step 5: Apply strike intensity scaling
            var physicalDamage = baseDamage * Math.Max(0.1, ctx.StrikeIntensity);

            // Step 6: Apply magical amplification (stub — always 0 for now)
            var amplification = 0.0;
            if (weapon.MagicState.IsMagicDependent)
            {
                var magicCtx = new MagicFlowContext(weapon, attacker, 0.0, false);
                var magicResult = _magicFlow.ApplyReinforcement(magicCtx, defs);
                attacker = magicResult.UpdatedWielder;
                weapon = magicResult.UpdatedItem;
                events.AddRange(magicResult.Events);
            }

            // Step 7: Apply weapon effects (use attacker as target placeholder for EffectsContext)
            var effectsCtx = _effectsBuilder.Build(
                TriggerType.OnImpact, ctx.Tick, weapon, attacker, attacker,
                contactPartId, physicalDamage, ctx.StrikeIntensity, amplification, defs);
            var effectsResult = _effects.ApplyEffects(effectsCtx, defs);
            var effectsDamage = effectsResult.DamageModifierDelta;
            attacker.StaminaCurrent += effectsResult.StaminaDelta;
            attacker.LifeforceCurrent += effectsResult.LifeforceDelta;
            events.AddRange(effectsResult.Events);

            // Step 8: Resolve target damage via IDamageable
            var totalDamage = physicalDamage + amplification + effectsDamage;
            var targetHardness = target.SurfaceHardness;
            var dealt = target.ApplyDamage(Math.Max(0.0, totalDamage));
            var destroyed = !target.IsTargetable;

            events.Add(new GameEvent(ctx.Tick, "DAMAGE_DEALT", new Dictionary<string, string>
            {
                ["physical"] = physicalDamage.ToString("F2"),
                ["effects"] = effectsDamage.ToString("F2"),
                ["total"] = totalDamage.ToString("F2"),
                ["dealt"] = dealt.ToString("F2"),
                ["targetKind"] = target.Kind.ToString(),
                ["destroyed"] = destroyed.ToString()
            }));

            // Steps 9–12: Weapon-side resolution
            weapon = ResolveWeaponSide(weapon, attacker, contactPartId, ctx.StrikeIntensity,
                targetHardness, ctx.Tick, defs, events);

            var damage = new DamageBreakdown(physicalDamage, amplification, effectsDamage, totalDamage);

            return new UniversalAttackResult(damage, events, attacker, weapon, destroyed);
        }

        // ── Shared weapon-side resolution (Steps 9–12) ─────────────────

        private ItemInstance ResolveWeaponSide(
            ItemInstance weapon,
            ICreatureStats attacker,
            EntityId contactPartId,
            double strikeIntensity,
            double targetHardness,
            long tick,
            IDefinitionStore defs,
            List<IGameEvent> events)
        {
            // Step 9: Apply weapon impact stress
            var stressCtx = new StressSolveContext(weapon, attacker, strikeIntensity, contactPartId);
            var stressResult = _stressSolver.Solve(stressCtx, defs);
            events.AddRange(stressResult.Events);

            // If reinforcement is needed, flow magic
            if (stressResult.ReinforcementRequired && stressResult.ReinforcementDeficit > 0)
            {
                var flowCtx = new MagicFlowContext(weapon, attacker, stressResult.ReinforcementDeficit, false);
                var flowResult = _magicFlow.ApplyReinforcement(flowCtx, defs);
                attacker = flowResult.UpdatedWielder;
                weapon = flowResult.UpdatedItem;
                events.AddRange(flowResult.Events);
            }

            // Step 10: Apply weapon durability wear
            var wearRequest = new DurabilityWearRequest(
                ContactPartId: contactPartId,
                ImpactSeverity: strikeIntensity,
                TargetHardness: targetHardness,
                ContactSelectionRoll: (int)(tick & 0x7FFFFFFF));
            var wearResult = _durability.ApplyWear(weapon, wearRequest, defs);
            weapon = wearResult.UpdatedItem;
            events.AddRange(wearResult.Events);

            // Step 11: Apply instability change (if weapon has magic components)
            if (weapon.MagicState.IsMagicDependent)
            {
                var instabilityAmount = strikeIntensity * 0.05; // small instability per swing
                var instCtx = new InstabilityContext(weapon, contactPartId, instabilityAmount, false);
                var instResult = _instability.Apply(instCtx, defs);
                weapon = instResult.UpdatedItem;
                events.AddRange(instResult.Events);
            }

            // Step 12: Check cascade (if any joints may have failed from stress or degraded tolerance)
            if (wearResult.PartsBroken.Count > 0 || weapon.StressState.IsOverstressed)
            {
                var cascadeResult = _cascade.Resolve(weapon, defs, defs.Limits);
                weapon = cascadeResult.UpdatedItem;
                events.AddRange(cascadeResult.Events);

                if (cascadeResult.DetachedPartRoots.Count > 0)
                {
                    events.Add(new GameEvent(tick, "WEAPON_PARTS_DETACHED", new Dictionary<string, string>
                    {
                        ["count"] = cascadeResult.DetachedPartRoots.Count.ToString()
                    }));
                }
            }

            return weapon;
        }

        // ── Helpers ────────────────────────────────────────────────────

        private static double ComputeStaminaCost(ItemDerivedStats derived, double handlingRatio)
        {
            const double baseStaminaCost = 8.0;
            var complexityPenalty = 1.0 + (derived.ComplexityScore / 100.0);
            var handlingPenalty = 1.0 / Math.Max(0.3, handlingRatio);
            return baseStaminaCost * complexityPenalty * handlingPenalty;
        }

        private static AttackResult BlockedResult(AttackContext ctx, List<IGameEvent> events)
        {
            return new AttackResult(
                Damage: ZeroDamage,
                StatusAppliedOrUpdated: Array.Empty<StatusEffectInstance>(),
                Events: events,
                UpdatedAttacker: ctx.Attacker,
                UpdatedDefender: ctx.Defender,
                UpdatedWeapon: ctx.AttackerWeapon,
                UpdatedDefenderArmor: ctx.DefenderArmor,
                DefenderDefeated: false);
        }

        private static readonly DamageBreakdown ZeroDamage = new(0.0, 0.0, 0.0, 0.0);
    }
}
