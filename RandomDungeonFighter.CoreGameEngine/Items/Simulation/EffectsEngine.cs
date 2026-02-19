using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Events;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;

namespace RandomDungeonFighter.CoreGameEngine.Items.Simulation
{
    /// <summary>
    /// Restrained, deterministic effect engine.
    /// - Effects are sourced from currently-attached parts (no ghost persistence).
    /// - Trigger evaluation order is deterministic by (PartId, EffectId).
    /// - Scaling uses only approved axes from EffectDef.ScalingInputs and the numeric values in EffectsContext.
    /// - Stacking follows EffectDef.StackingRule with hard caps from HardLimitsDef.
    /// </summary>
    public sealed class EffectsEngine : IEffectsEngine
    {
        public EffectsResult ApplyEffects(EffectsContext ctx, IDefinitionStore defs)
        {
            var events = new List<IGameEvent>();
            var statusChanges = new List<StatusEffectInstance>();

            // Collect active effect bindings from the item (deterministic order)
            var bindings = CollectEffectBindings(ctx.SourceItem, defs);

            // Filter by trigger
            var triggered = bindings
                .Where(b => b.Effect.Trigger == ctx.Trigger)
                .OrderBy(b => b.SourcePartId.Value)
                .ThenBy(b => b.Effect.Id.Value, StringComparer.Ordinal)
                .ToList();

            // Apply stacking rules per EffectDef
            var stacked = ApplyStacking(triggered, defs.Limits);

            double damageDelta = 0.0;
            double lifeforceDelta = 0.0;
            double staminaDelta = 0.0;

            // Track multiplier contributions with a hard cap
            double totalMultiplier = 1.0;

            foreach (var inst in stacked)
            {
                var eff = inst.Effect;
                var scalar = ComputeScalar(ctx, eff, defs);

                switch (eff.Category)
                {
                    case EffectCategory.DamageModifier:
                    {
                        // Flat damage
                        var flat = eff.Magnitude.Flat * scalar;

                        // Multiplier: constrained to avoid recursive multipliers
                        var mul = eff.Magnitude.Multiplier <= 0 ? 1.0 : eff.Magnitude.Multiplier;
                        // Convert to delta multiplier: multiply totalMultiplier but cap globally
                        var proposed = totalMultiplier * (1.0 + ((mul - 1.0) * scalar));
                        totalMultiplier = Math.Min(defs.Limits.MaxTotalDamageMultiplierFromEffects, proposed);

                        damageDelta += flat;

                        // Elemental overlay is modeled as damage delta for now (data-driven event only)
                        if (eff.Magnitude.Elemental is not null)
                        {
                            events.Add(new GameEvent(ctx.Tick, "EFFECT_ELEMENTAL_OVERLAY", new Dictionary<string,string>{
                                ["effectId"] = eff.Id.Value,
                                ["elementId"] = eff.Magnitude.Elemental.ElementId,
                                ["amount"] = (eff.Magnitude.Elemental.Amount * scalar).ToString("R")
                            }));
                        }
                        break;
                    }

                    case EffectCategory.Status:
                    {
                        // Status application: requires duration from binding override or uses a safe default.
                        var duration = inst.DurationSeconds ?? 3.0;
                        var stacks = Math.Clamp(inst.StacksToApply, 1, defs.Limits.MaxStacksPerEffectType);

                        statusChanges.Add(new StatusEffectInstance(
                            StatusId: eff.Id,
                            SourceItemId: ctx.SourceItem.ItemId,
                            TargetId: ctx.TargetCharacter.CharacterId,
                            Stacks: stacks,
                            RemainingSeconds: duration));

                        events.Add(new GameEvent(ctx.Tick, "STATUS_APPLIED", new Dictionary<string,string>{
                            ["statusId"] = eff.Id.Value,
                            ["stacks"] = stacks.ToString(),
                            ["duration"] = duration.ToString("R")
                        }));
                        break;
                    }

                    case EffectCategory.Resource:
                    {
                        // Resource effects: use Magnitude.Flat as positive restore or negative drain.
                        // Apply per-trigger, deterministic.
                        var lf = eff.Magnitude.Flat * scalar;

                        // Cap on-hit restore to prevent infinite loops
                        var maxRestore = defs.Limits.MaxOnHitLifeforceRestoreFraction * ctx.SourceCharacter.LifeforceMax;
                        if (lf > 0) lf = Math.Min(lf, maxRestore);

                        lifeforceDelta += lf;

                        // Also apply resource cost (if any) as a drain
                        if (eff.ResourceCost is not null)
                        {
                            lifeforceDelta -= Math.Max(0.0, eff.ResourceCost.LifeforceCost);
                            staminaDelta  -= Math.Max(0.0, eff.ResourceCost.StaminaCost);
                        }

                        events.Add(new GameEvent(ctx.Tick, "RESOURCE_EFFECT", new Dictionary<string,string>{
                            ["effectId"] = eff.Id.Value,
                            ["lifeforceDelta"] = lf.ToString("R")
                        }));
                        break;
                    }

                    case EffectCategory.Structural:
                    {
                        // Structural modifiers are handled by stress/magic subsystems.
                        // Here we only emit an event; subsystems should query active effects by id.
                        events.Add(new GameEvent(ctx.Tick, "STRUCTURAL_EFFECT_ACTIVE", new Dictionary<string,string>{
                            ["effectId"] = eff.Id.Value
                        }));
                        break;
                    }
                }
            }

            // Apply capped multiplier to base damage after all additions
            var multiplierDelta = (ctx.BaseDamage * totalMultiplier) - ctx.BaseDamage;
            damageDelta += multiplierDelta;

            return new EffectsResult(
                DamageModifierDelta: damageDelta,
                StatusChanges: statusChanges,
                LifeforceDelta: lifeforceDelta,
                StaminaDelta: staminaDelta,
                Events: events);
        }

        private static double ComputeScalar(EffectsContext ctx, EffectDef eff, IDefinitionStore defs)
        {
            // Multiplicative scalar built from normalized approved axes; defaults to 1.0.
            if (eff.ScalingInputs is null || eff.ScalingInputs.Count == 0)
                return 1.0;

            double scalar = 1.0;

            foreach (var input in eff.ScalingInputs)
            {
                scalar *= input switch
                {
                    ScalingInput.EdgeMass => Safe01(ctx.EdgeMass / 50.0),
                    ScalingInput.Leverage => Safe01(ctx.Leverage / 10.0),
                    ScalingInput.StrikeIntensity => Safe01(ctx.StrikeIntensity),
                    ScalingInput.AmplificationMagnitude => Safe01(ctx.AmplificationMagnitude / 5.0),
                    ScalingInput.InstabilityLevel => Safe01(ctx.InstabilityLevel / Math.Max(1.0, defs.Limits.InstabilityMax)),
                    ScalingInput.HandlingRatio => Safe01(ctx.HandlingRatio / 2.0),
                    ScalingInput.ComplexityScore => Safe01(ctx.ComplexityScore / 500.0),
                    ScalingInput.MaterialQuality => Safe01(ctx.MaterialQuality / (double)Math.Max(1, defs.Limits.MQMax)),
                    ScalingInput.AssemblyQuality => Safe01(ctx.AssemblyQuality / (double)Math.Max(1, defs.Limits.AQMax)),
                    _ => 1.0
                };
            }

            // Keep bounded
            return Math.Clamp(scalar, 0.0, 5.0);
        }

        private static double Safe01(double v) => Math.Clamp(v, 0.0, 1.0);

        private sealed record BoundEffectInstance(
            EntityId SourcePartId,
            EffectDef Effect,
            double? DurationSeconds,
            int StacksToApply);

        private static IReadOnlyList<BoundEffectInstance> CollectEffectBindings(ItemInstance item, IDefinitionStore defs)
        {
            var list = new List<BoundEffectInstance>();

            foreach (var part in item.Parts.Values.OrderBy(p => p.PartId.Value))
            {
                if (!defs.TryGetPart(part.DefinitionId, out var partDef))
                    continue;

                foreach (var bind in partDef.Effects.OrderBy(e => e.EffectDefId.Value, StringComparer.Ordinal))
                {
                    if (!defs.TryGetEffect(bind.EffectDefId, out var eff))
                        continue;

                    list.Add(new BoundEffectInstance(
                        SourcePartId: part.PartId,
                        Effect: eff,
                        DurationSeconds: bind.DurationOverride?.Seconds,
                        StacksToApply: Math.Max(1, eff.MaxStacks)));
                }
            }

            return list;
        }

        private static IReadOnlyList<BoundEffectInstance> ApplyStacking(
            IReadOnlyList<BoundEffectInstance> effects,
            HardLimitsDef limits)
        {
            var result = new List<BoundEffectInstance>();

            foreach (var group in effects.GroupBy(e => e.Effect.Id.Value, StringComparer.Ordinal).OrderBy(g => g.Key, StringComparer.Ordinal))
            {
                var ordered = group.ToList();

                var eff = ordered[0].Effect;
                var maxStacks = Math.Clamp(eff.MaxStacks, 1, limits.MaxStacksPerEffectType);

                switch (eff.StackingRule)
                {
                    case StackingRule.DoesNotStack:
                        result.Add(ordered[0] with { StacksToApply = 1 });
                        break;

                    case StackingRule.StackUpToN:
                        result.Add(ordered[0] with { StacksToApply = Math.Min(maxStacks, ordered.Count) });
                        break;

                    case StackingRule.ReplaceWeaker:
                        // Choose the strongest by comparing flat+multiplier (deterministic tie-breaker by SourcePartId)
                        var best = ordered
                            .OrderByDescending(o => (o.Effect.Magnitude.Flat + o.Effect.Magnitude.Multiplier))
                            .ThenBy(o => o.SourcePartId.Value)
                            .First();
                        result.Add(best with { StacksToApply = 1 });
                        break;

                    case StackingRule.RefreshDuration:
                        // Apply as single instance; duration is handled by game state (refresh).
                        result.Add(ordered[0] with { StacksToApply = 1 });
                        break;
                }
            }

            return result;
        }
    }
}
