using System.Collections.Generic;
using RandomDungeonFighter.Core.Items.Common;
using RandomDungeonFighter.Core.Items.Definitions;
using RandomDungeonFighter.Core.Items.Events;
using RandomDungeonFighter.Core.Items.Instances;

namespace RandomDungeonFighter.Core.Items.Simulation
{
    public sealed record StressSolveContext(
        ItemInstance Item,
        CharacterInstance? Wielder,
        double ImpactSeverity,
        EntityId ContactPartId);

    public sealed record StressSolveResult(
        bool ReinforcementRequired,
        double ReinforcementDeficit,
        IReadOnlyList<IGameEvent> Events);

    public interface IStressSolver
    {
        StressSolveResult Solve(StressSolveContext ctx, IDefinitionStore defs);
    }
}
