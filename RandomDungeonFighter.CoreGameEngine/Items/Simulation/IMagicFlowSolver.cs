using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Events;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;

namespace RandomDungeonFighter.CoreGameEngine.Items.Simulation
{
    public sealed record MagicFlowContext(
        ItemInstance Item,
        ICreatureStats Wielder,
        double ReinforcementDeficit,
        bool IsPassive);

    public sealed record MagicFlowResult(
        ICreatureStats UpdatedWielder,
        ItemInstance UpdatedItem,
        IReadOnlyList<IGameEvent> Events);

    public interface IMagicFlowSolver
    {
        MagicFlowResult ApplyReinforcement(MagicFlowContext ctx, IDefinitionStore defs);
    }
}
