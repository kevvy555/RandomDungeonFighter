using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Events;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;

namespace RandomDungeonFighter.CoreGameEngine.Items.Simulation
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
