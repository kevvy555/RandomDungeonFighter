using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Events;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;

namespace RandomDungeonFighter.CoreGameEngine.Items.Simulation
{
    public sealed record StressSolveContext(
        ItemInstance Item,
        ICreatureStats? Wielder,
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
