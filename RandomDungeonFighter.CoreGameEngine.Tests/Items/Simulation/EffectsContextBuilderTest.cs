using RandomDungeonFighter.CoreGameEngine.Items.Assembly;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.CoreGameEngine.Items.Simulation;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Tests.Support;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Items.Simulation;

[TestFixture]
public sealed class EffectsContextBuilderTest
{
    [Test]
    public void Build_populates_scaling_axes_from_derived_stats()
    {
        var defs = StubDefinitions.CreateStore();
        var derived = new DerivedStatsService(new MaterialAggregationService());
        var builder = new EffectsContextBuilder(derived);
        var weapon = DefaultWeaponCatalog.BuildWarPick(defs, EntityId.New(), new DefinitionId("mat_iron"));
        Assert.That(weapon, Is.Not.Null);

        var source = new MinimalCreatureStats(EntityId.New()) { Strength = 50 };
        var ctx = builder.Build(
            TriggerType.OnImpact,
            tick: 5,
            item: weapon!,
            source: source,
            target: new MinimalCreatureStats(EntityId.New()),
            contactPartId: weapon!.RootPartId,
            baseDamage: 25,
            strikeIntensity: 0.8,
            amplificationMagnitude: 0.2,
            defs);

        Assert.Multiple(() =>
        {
            Assert.That(ctx.Trigger, Is.EqualTo(TriggerType.OnImpact));
            Assert.That(ctx.Tick, Is.EqualTo(5));
            Assert.That(ctx.BaseDamage, Is.EqualTo(25));
            Assert.That(ctx.HandlingRatio, Is.GreaterThan(0));
            Assert.That(ctx.ComplexityScore, Is.GreaterThanOrEqualTo(0));
        });
    }
}
