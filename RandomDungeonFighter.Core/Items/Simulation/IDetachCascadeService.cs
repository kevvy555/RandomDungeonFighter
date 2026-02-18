using System.Collections.Generic;
using RandomDungeonFighter.Core.Items.Definitions;
using RandomDungeonFighter.Core.Items.Events;
using RandomDungeonFighter.Core.Items.Instances;
using RandomDungeonFighter.Core.Items.Common;

namespace RandomDungeonFighter.Core.Items.Simulation
{
    public sealed record DetachCascadeResult(
        ItemInstance UpdatedItem,
        IReadOnlyList<EntityId> DetachedPartRoots,
        IReadOnlyList<IGameEvent> Events);

    public interface IDetachCascadeService
    {
        DetachCascadeResult Resolve(ItemInstance item, IDefinitionStore defs, HardLimitsDef limits);
    }
}
