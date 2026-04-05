using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Events;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Utilities;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;
using RandomDungeonFighter.CoreGameEngine.Physical;

namespace RandomDungeonFighter.CoreGameEngine.Items.Magic
{
    /// <summary>
    /// Passive drain + collapse behavior for magic-dependent items.
    /// If lifeforce reaches 0: all magic effects deactivate (handled elsewhere) and magic-dependent structures may collapse.
    /// Here: we collapse deterministically by detaching all magic-dependent joints' child roots (bounded by cascade iteration limits).
    /// </summary>
    public sealed class MagicCollapseService : IMagicCollapseService
    {
        private readonly ILifeforceService _lifeforce;
        private readonly IItemAssemblyService _assembly;
        private readonly IMagicDependencyService _dep;

        public MagicCollapseService(ILifeforceService lifeforce, IItemAssemblyService assembly, IMagicDependencyService dep)
        {
            _lifeforce = lifeforce;
            _assembly = assembly;
            _dep = dep;
        }

        public PassiveMagicTickResult TickPassiveMagic(
            ItemInstance item,
            ICreatureStats wielder,
            PassiveMagicTickRequest request,
            IDefinitionStore defs,
            IValidationService validation,
            ValidationContext ctx)
        {
            var events = new List<IGameEvent>();

            _dep.Cleanup(item);

            if (!item.MagicState.IsMagicDependent || item.MagicState.MagicDependentJoints.Count == 0)
            {
                item.MagicState.PassiveDrainPerMinuteEstimate = 0.0;
                return new PassiveMagicTickResult(item, 0.0, wielder.LifeforceCurrent <= 0.0, false, events);
            }

            var deltaSeconds = Math.Max(0.0, request.DeltaSeconds);

            // Passive drain proportional to how many dependent joints exist, capped by hard limit fraction per minute.
            var joints = item.MagicState.MagicDependentJoints.Count;
            var basePerMinute = defs.Limits.MaxPassiveDrainFractionPerMinute * wielder.LifeforceMax;

            // Scale: each joint adds 10% of base, but cap at basePerMinute
            var perMinute = Math.Min(basePerMinute, basePerMinute * Math.Min(1.0, 0.10 * joints));
            item.MagicState.PassiveDrainPerMinuteEstimate = perMinute;

            // Resting reduces drain slightly (but not to zero)
            if (request.IsResting)
                perMinute *= 0.75;

            var amount = perMinute * (deltaSeconds / 60.0);
            var d = _lifeforce.Drain(wielder, amount);

            if (d.Drained > 0)
            {
                events.Add(new GameEvent(0, "MAGIC_PASSIVE_DRAIN", new Dictionary<string,string>{
                    ["itemId"] = item.ItemId.ToString(),
                    ["drained"] = d.Drained.ToString("R"),
                    ["remaining"] = d.Remaining.ToString("R"),
                    ["dependentJoints"] = joints.ToString()
                }));
            }

            if (!d.Depleted)
                return new PassiveMagicTickResult(item, d.Drained, false, false, events);

            // Lifeforce is now zero: collapse risk becomes immediate and deterministic. No grace period.
            events.Add(new GameEvent(0, "MAGIC_LIFEFORCE_DEPLETED", new Dictionary<string,string>{
                ["characterId"] = wielder.CharacterId.ToString(),
                ["itemId"] = item.ItemId.ToString()
            }));

            // Collapse: detach children of all magic-dependent joints, bounded by MaxDetachCascadeIterations.
            var collapsed = false;

            var dependentKeys = item.MagicState.MagicDependentJoints.OrderBy(k => k, StringComparer.Ordinal).ToList();

            // Map keys to current connections
            var keyToConn = item.Connections
                .Where(c => dependentKeys.Contains(ConnectionKey.Of(c)))
                .OrderBy(c => c.ParentPartId.Value)
                .ThenBy(c => c.ChildPartId.Value)
                .ToList();

            var iterations = 0;
            foreach (var conn in keyToConn)
            {
                if (iterations >= defs.Limits.MaxDetachCascadeIterations)
                    break;

                // Detach child root
                var res = _assembly.Detach(item, conn.ChildPartId, defs, validation, ctx);
                item = res.Item;
                events.AddRange(res.Events);

                iterations++;
                collapsed = true;
            }

            // Clear dependency state after collapse
            item.MagicState.MagicDependentJoints.Clear();
            item.MagicState.IsMagicDependent = false;

            if (collapsed)
            {
                events.Add(new GameEvent(0, "MAGIC_DEPENDENT_COLLAPSE", new Dictionary<string,string>{
                    ["itemId"] = item.ItemId.ToString(),
                    ["detachedCount"] = iterations.ToString()
                }));
            }

            return new PassiveMagicTickResult(item, d.Drained, true, collapsed, events);
        }
    }
}
