using System.Collections.Generic;
using RandomDungeonFighter.Core.Items.Definitions;
using RandomDungeonFighter.Core.Items.Events;
using RandomDungeonFighter.Core.Items.Instances;

namespace RandomDungeonFighter.Core.Items.Simulation
{
    public sealed record MagicFlowContext(
        ItemInstance Item,
        CharacterInstance Wielder,
        double ReinforcementDeficit,
        bool IsPassive);

    public sealed record MagicFlowResult(
        CharacterInstance UpdatedWielder,
        ItemInstance UpdatedItem,
        IReadOnlyList<IGameEvent> Events);

    public interface IMagicFlowSolver
    {
        MagicFlowResult ApplyReinforcement(MagicFlowContext ctx, IDefinitionStore defs);
    }
}
