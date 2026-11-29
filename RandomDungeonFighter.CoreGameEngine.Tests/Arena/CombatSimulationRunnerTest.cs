using RandomDungeonFighter.CoreGameEngine.Arena;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Tests.Support;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Arena;

[TestFixture]
public sealed class CombatSimulationRunnerTest
{
    [Test]
    public void RunToCompletion_produces_report_with_actions()
    {
        var defs = StubDefinitions.CreateStore();
        var bootstrap = CombatSimulationBootstrap.Create(defs, seed: 12345);
        var runner = new CombatSimulationRunner(bootstrap);
        var scenario = CombatScenario.CreateDefault(seed: 12345) with { MaxRounds = 5 };

        runner.Initialize(scenario);
        runner.RunToCompletion();
        var report = runner.BuildReport();

        Assert.That(runner.State, Is.EqualTo(CombatSimulationState.Completed));
        Assert.That(report.Rounds, Is.Not.Empty);
        Assert.That(report.Summary.TotalActions, Is.GreaterThan(0));
        Assert.That(report.InitialCombatants, Has.Count.EqualTo(2));
        Assert.That(report.FinalCombatants, Has.Count.EqualTo(2));
    }

    [Test]
    public void StepRound_player_only_executes_one_side()
    {
        var defs = StubDefinitions.CreateStore();
        var bootstrap = CombatSimulationBootstrap.Create(defs, seed: 99);
        var runner = new CombatSimulationRunner(bootstrap);
        var scenario = CombatScenario.CreateDefault(seed: 99) with
        {
            AttackMode = CombatAttackMode.PlayerOnly,
            MaxRounds = 3
        };

        runner.Initialize(scenario);
        Assert.That(runner.StepRound(), Is.True);

        var round = runner.Rounds[0];
        Assert.That(round.Actions, Has.Count.EqualTo(1));
        Assert.That(round.Actions[0].ActorRole, Is.EqualTo(CombatantSide.Player));
    }

    [Test]
    public void Report_round_trip_preserves_schema()
    {
        var defs = StubDefinitions.CreateStore();
        var runner = new CombatSimulationRunner(CombatSimulationBootstrap.Create(defs, 7));
        runner.Initialize(CombatScenario.CreateDefault(7) with { MaxRounds = 2 });
        runner.RunToCompletion();

        var report = runner.BuildReport();
        var json = CombatTestReportExporter.Serialize(report);
        var loaded = CombatTestReportExporter.Deserialize(json);

        Assert.That(loaded.SchemaVersion, Is.EqualTo(CombatTestReport.CurrentSchemaVersion));
        Assert.That(loaded.Scenario.Seed, Is.EqualTo(7));
        Assert.That(loaded.Summary.TotalActions, Is.EqualTo(report.Summary.TotalActions));
    }
}
