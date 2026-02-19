using System;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;

namespace RandomDungeonFighter.CoreGameEngine.Items.Simulation
{
    public sealed class EffectsContextBuilder
    {
        private readonly IDerivedStatsService _derived;

        public EffectsContextBuilder(IDerivedStatsService derived)
        {
            _derived = derived;
        }

        public EffectsContext Build(
            TriggerType trigger,
            long tick,
            ItemInstance item,
            CharacterInstance source,
            CharacterInstance target,
            EntityId contactPartId,
            double baseDamage,
            double strikeIntensity,
            double amplificationMagnitude,
            IDefinitionStore defs)
        {
            var d = _derived.ComputeItem(item, source, defs);

            // EdgeMass/Leverage are approximations until explicit tagging exists.
            var edgeMass = Math.Max(0.0, d.DamagePotential * 0.35);
            var leverage = Math.Max(0.0, Math.Sqrt(Math.Max(0.0, d.RotationalInertia)) / Math.Max(1e-6, d.TotalMass));

            // Instability is not fully implemented yet; use risk indicator as placeholder.
            var instability = d.InstabilityRiskIndicator;

            var handlingRatio = source.Stats.TryGetValue("strength", out var str) ? (str / Math.Max(1e-6, d.HandlingDemand)) : (50.0 / Math.Max(1e-6, d.HandlingDemand));

            // Material/assembly quality proxies: weighted average by part mass is future; for now use max MQ/AQ observed.
            var mq = item.Parts.Values.Count == 0 ? 0 : item.Parts.Values.Max(p => p.MQ);
            var aq = item.Parts.Values.Count == 0 ? 0 : item.Parts.Values.Max(p => p.AQ);

            return new EffectsContext(
                Trigger: trigger,
                Tick: tick,
                SourceItem: item,
                SourceCharacter: source,
                TargetCharacter: target,
                ContactPartId: contactPartId,
                BaseDamage: baseDamage,
                StrikeIntensity: strikeIntensity,
                AmplificationMagnitude: amplificationMagnitude,
                EdgeMass: edgeMass,
                Leverage: leverage,
                InstabilityLevel: instability,
                HandlingRatio: handlingRatio,
                ComplexityScore: d.ComplexityScore,
                MaterialQuality: mq,
                AssemblyQuality: aq
            );
        }
    }
}
