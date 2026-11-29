using RandomDungeonFighter.CoreGameEngine.Arena;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;

namespace RandomDungeonFighter.CombatTestTool.Services;

/// <summary>Shared application state for scenario setup and simulation runs.</summary>
public sealed class AppSession
{
    public CombatScenario Scenario { get; set; } = CombatScenario.CreateDefault();
    public CombatSimulationBootstrap? Bootstrap { get; private set; }
    public CombatSimulationRunner? Runner { get; private set; }
    public CombatTestReport? LastReport { get; set; }
    public IDefinitionStore? DefinitionStore { get; private set; }

    public void EnsureBootstrap(CombatTestDefinitionService definitions, int seed)
    {
        DefinitionStore ??= definitions.LoadDefinitionStore();
        Bootstrap ??= CombatSimulationBootstrap.Create(DefinitionStore, seed);
    }

    public void ResetSimulation()
    {
        Runner = null;
        LastReport = null;
        if (Bootstrap is not null && DefinitionStore is not null)
            Bootstrap = CombatSimulationBootstrap.Create(DefinitionStore, Scenario.Seed);
    }

    public void BeginSimulation(CombatTestDefinitionService definitions)
    {
        EnsureBootstrap(definitions, Scenario.Seed);
        Runner = new CombatSimulationRunner(Bootstrap!);
        Runner.Initialize(Scenario);
        LastReport = null;
    }

    public void CompleteSimulation()
    {
        if (Runner is null)
            return;
        LastReport = Runner.BuildReport();
    }
}
