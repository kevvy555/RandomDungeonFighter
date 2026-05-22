using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Simulation;
using RandomDungeonFighter.CoreGameEngine.Tests.Support;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Items.Simulation;

[TestFixture]
public sealed class InstabilityEngineTest
{
    [Test]
    public void Apply_zero_added_instability_does_not_emit_events()
    {
        var defs = StubDefinitions.CreateStore();
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("v1.0"), EntityId.New(), EntityId.New());
        var engine = new InstabilityEngine();
        var ctx = new InstabilityContext(item, EntityId.New(), 0, FromAmplification: false);

        var result = engine.Apply(ctx, defs);

        Assert.That(result.CollapseTriggered, Is.False);
        Assert.That(result.Events, Is.Empty);
    }

    [Test]
    public void Apply_exceeds_collapse_threshold_triggers_collapse()
    {
        var defs = StubDefinitions.CreateStore();
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("v1.0"), EntityId.New(), EntityId.New());
        item.MagicState.InstabilityLevel = defs.Limits.InstabilityCollapseThreshold - 1;
        var engine = new InstabilityEngine();
        var ctx = new InstabilityContext(item, EntityId.New(), 5, FromAmplification: true);

        var result = engine.Apply(ctx, defs);

        Assert.That(result.CollapseTriggered, Is.True);
        Assert.That(result.Events.Any(e => e.EventType == "INSTABILITY_COLLAPSE"), Is.True);
    }
}
