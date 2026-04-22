using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Events;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Items.Simulation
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
