using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Tests.Support;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Combat;

[TestFixture]
public sealed class CombatAttackBuilderTest
{
    [Test]
    public void Build_produces_attack_with_positive_raw_damage()
    {
        var defs = StubDefinitions.CreateStore();
        var derived = new DerivedStatsService(new MaterialAggregationService());
        var sut = new CombatAttackBuilder(new CombatContactPartSelector(), derived);
        var weapon = BuildWeapon(defs);
        var attacker = new MinimalCreatureStats(EntityId.New()) { Strength = 50 };

        var result = sut.Build(weapon, attacker, defs, contactRoll: 0);

        Assert.Multiple(() =>
        {
            Assert.That(result.Attack.RawDamage, Is.GreaterThan(0));
            Assert.That(result.ContactPartId, Is.Not.EqualTo(default(EntityId)));
        });
    }

    private static ItemInstance BuildWeapon(IDefinitionStore defs)
    {
        var rootId = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), defs.DefinitionVersion, EntityId.New(), rootId);
        item.Parts[rootId] = new ItemPartComponent(
            rootId, new DefinitionId("finish_blade_short"), new DefinitionId("mat_iron"),
            mq: 60, aq: 60, Transform3D.Identity,
            new DurabilityState(1), new InstabilityState(0), 0.2, 0.05, 0.02);
        return item;
    }
}
