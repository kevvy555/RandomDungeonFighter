using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Events;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;

namespace RandomDungeonFighter.CoreGameEngine.Items.Simulation
{
    /// <summary>
    /// Minimal implementation of <see cref="IMagicFlowSolver"/>.
    /// Computes amplification magnitude from active amplifier count and drains lifeforce
    /// proportional to the reinforcement deficit. Full magic-flow topology is deferred.
    /// </summary>
    public sealed class MagicFlowSolver : IMagicFlowSolver
    {
        private const double BaseLifeforceCostPerDeficit = 0.5;
        private const double BaseAmplificationPerAmplifier = 0.1;

        public MagicFlowResult ApplyReinforcement(MagicFlowContext ctx, IDefinitionStore defs)
        {
            var events = new List<IGameEvent>();
            var item = ctx.Item;
            var wielder = ctx.Wielder;

            if (!item.MagicState.IsMagicDependent || ctx.ReinforcementDeficit <= 0.0)
            {
                return new MagicFlowResult(wielder, item, events);
            }

            // Compute lifeforce cost proportional to the deficit
            var costPerStress = defs.Limits.ReinforcementLifeforceCostPerStress;
            var lifeforceCost = ctx.ReinforcementDeficit * costPerStress;

            // Check if wielder can afford it
            var available = wielder.LifeforceCurrent;
            var actualDrain = Math.Min(lifeforceCost, available);
            wielder.LifeforceCurrent -= actualDrain;

            var reinforcementApplied = actualDrain >= lifeforceCost;

            if (reinforcementApplied)
            {
                events.Add(new GameEvent(0, "REINFORCEMENT_APPLIED", new Dictionary<string, string>
                {
                    ["deficit"] = ctx.ReinforcementDeficit.ToString("F3"),
                    ["lifeforceCost"] = actualDrain.ToString("F3")
                }));
            }
            else
            {
                // Insufficient lifeforce — reinforcement partially or fully failed
                events.Add(new GameEvent(0, "REINFORCEMENT_FAILED", new Dictionary<string, string>
                {
                    ["deficit"] = ctx.ReinforcementDeficit.ToString("F3"),
                    ["available"] = available.ToString("F3"),
                    ["required"] = lifeforceCost.ToString("F3")
                }));
            }

            if (wielder.LifeforceCurrent <= 0.0)
            {
                events.Add(new GameEvent(0, "LIFEFORCE_DEPLETED", new Dictionary<string, string>
                {
                    ["characterId"] = wielder.CharacterId.ToString()
                }));
            }

            return new MagicFlowResult(wielder, item, events);
        }
    }
}
