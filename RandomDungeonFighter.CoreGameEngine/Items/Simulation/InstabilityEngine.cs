using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Events;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;

namespace RandomDungeonFighter.CoreGameEngine.Items.Simulation
{
    /// <summary>
    /// Accumulates instability on an item's <see cref="ItemMagicState.InstabilityLevel"/>
    /// and triggers collapse when thresholds are exceeded.
    /// </summary>
    public sealed class InstabilityEngine : IInstabilityEngine
    {
        public InstabilityResult Apply(InstabilityContext ctx, IDefinitionStore defs)
        {
            var item = ctx.Item;
            var events = new List<IGameEvent>();

            var added = Math.Max(0.0, ctx.AddedInstability);
            if (added <= 0.0)
                return new InstabilityResult(item, events, CollapseTriggered: false);

            var before = item.MagicState.InstabilityLevel;
            var after = Math.Min(defs.Limits.InstabilityMax, before + added);
            item.MagicState.InstabilityLevel = after;

            events.Add(new GameEvent(0, "INSTABILITY_INCREASED", new Dictionary<string, string>
            {
                ["itemId"] = item.ItemId.ToString(),
                ["contactPartId"] = ctx.ContactPartId.ToString(),
                ["added"] = added.ToString("R"),
                ["before"] = before.ToString("R"),
                ["after"] = after.ToString("R"),
                ["fromAmplification"] = ctx.FromAmplification.ToString()
            }));

            // Critical threshold warning
            if (before < defs.Limits.InstabilityCriticalThreshold &&
                after >= defs.Limits.InstabilityCriticalThreshold)
            {
                events.Add(new GameEvent(0, "INSTABILITY_CRITICAL", new Dictionary<string, string>
                {
                    ["itemId"] = item.ItemId.ToString(),
                    ["level"] = after.ToString("R"),
                    ["threshold"] = defs.Limits.InstabilityCriticalThreshold.ToString()
                }));
            }

            // Collapse threshold
            if (after >= defs.Limits.InstabilityCollapseThreshold)
            {
                events.Add(new GameEvent(0, "INSTABILITY_COLLAPSE", new Dictionary<string, string>
                {
                    ["itemId"] = item.ItemId.ToString(),
                    ["level"] = after.ToString("R"),
                    ["threshold"] = defs.Limits.InstabilityCollapseThreshold.ToString()
                }));

                return new InstabilityResult(item, events, CollapseTriggered: true);
            }

            return new InstabilityResult(item, events, CollapseTriggered: false);
        }
    }
}
