using System.Collections.Generic;
using RandomDungeonFighter.Core.Items.Common;
using RandomDungeonFighter.Core.Items.Definitions;
using RandomDungeonFighter.Core.Items.Events;
using RandomDungeonFighter.Core.Items.Instances;

namespace RandomDungeonFighter.Core.Items.Simulation
{
    public sealed record InstabilityContext(
        ItemInstance Item,
        EntityId ContactPartId,
        double AddedInstability,
        bool FromAmplification);

    public sealed record InstabilityResult(
        ItemInstance UpdatedItem,
        IReadOnlyList<IGameEvent> Events,
        bool CollapseTriggered);

    public interface IInstabilityEngine
    {
        InstabilityResult Apply(InstabilityContext ctx, IDefinitionStore defs);
    }
}
