using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Simulation;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Tests.Support;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Items.Simulation;

[TestFixture]
public sealed class MagicFlowSolverTest
{
    [Test]
    public void ApplyReinforcement_drains_lifeforce_and_emits_applied_when_sufficient()
    {
        var defs = StubDefinitions.CreateStore();
        var solver = new MagicFlowSolver();
        var item = new ItemInstance(new SchemaVersion(1), defs.DefinitionVersion, EntityId.New(), EntityId.New());
        item.MagicState.IsMagicDependent = true;

        var wielder = new MinimalCreatureStats(EntityId.New())
        {
            LifeforceMax = 100,
            LifeforceCurrent = 100
        };

        var ctx = new MagicFlowContext(item, wielder, ReinforcementDeficit: 10, IsPassive: false);
        var result = solver.ApplyReinforcement(ctx, defs);

        var expectedCost = 10 * defs.Limits.ReinforcementLifeforceCostPerStress;
        Assert.Multiple(() =>
        {
            Assert.That(result.UpdatedWielder.LifeforceCurrent, Is.EqualTo(100 - expectedCost).Within(1e-6));
            Assert.That(result.Events.Any(e => e.EventType == "REINFORCEMENT_APPLIED"), Is.True);
        });
    }

    [Test]
    public void ApplyReinforcement_skips_when_not_magic_dependent()
    {
        var defs = StubDefinitions.CreateStore();
        var solver = new MagicFlowSolver();
        var item = new ItemInstance(new SchemaVersion(1), defs.DefinitionVersion, EntityId.New(), EntityId.New());
        var wielder = new MinimalCreatureStats(EntityId.New()) { LifeforceCurrent = 50 };

        var result = solver.ApplyReinforcement(
            new MagicFlowContext(item, wielder, ReinforcementDeficit: 10, IsPassive: false),
            defs);

        Assert.Multiple(() =>
        {
            Assert.That(result.UpdatedWielder.LifeforceCurrent, Is.EqualTo(50));
            Assert.That(result.Events, Is.Empty);
        });
    }

    [Test]
    public void ApplyReinforcement_emits_failed_when_lifeforce_insufficient()
    {
        var defs = StubDefinitions.CreateStore();
        var solver = new MagicFlowSolver();
        var item = new ItemInstance(new SchemaVersion(1), defs.DefinitionVersion, EntityId.New(), EntityId.New());
        item.MagicState.IsMagicDependent = true;

        var wielder = new MinimalCreatureStats(EntityId.New())
        {
            LifeforceMax = 100,
            LifeforceCurrent = 0.01
        };

        var result = solver.ApplyReinforcement(
            new MagicFlowContext(item, wielder, ReinforcementDeficit: 1000, IsPassive: false),
            defs);

        Assert.Multiple(() =>
        {
            Assert.That(result.Events.Any(e => e.EventType == "REINFORCEMENT_FAILED"), Is.True);
            Assert.That(result.UpdatedWielder.LifeforceCurrent, Is.EqualTo(0).Within(1e-6));
            Assert.That(result.Events.Any(e => e.EventType == "LIFEFORCE_DEPLETED"), Is.True);
        });
    }
}
