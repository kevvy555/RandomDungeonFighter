using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Magic;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Tests.Support;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Items.Magic;

[TestFixture]
public sealed class MagicCollapseServiceTest
{
    [Test]
    public void TickPassiveMagic_non_magic_item_has_zero_drain()
    {
        var defs = StubDefinitions.CreateStore();
        var item = new ItemInstance(new SchemaVersion(1), defs.DefinitionVersion, EntityId.New(), EntityId.New());
        var wielder = new MinimalCreatureStats(EntityId.New()) { LifeforceMax = 100, LifeforceCurrent = 100 };

        var service = new MagicCollapseService(
            new LifeforceService(),
            new ItemAssemblyService(),
            new MagicDependencyService());

        var ctx = new ValidationContext(
            GameMode.PvE,
            defs.DefinitionVersion,
            defs.Limits,
            ValidationScope.Runtime);

        var result = service.TickPassiveMagic(
            item,
            wielder,
            new PassiveMagicTickRequest(DeltaSeconds: 60, IsResting: false),
            defs,
            new ValidationService(),
            ctx);

        Assert.Multiple(() =>
        {
            Assert.That(result.LifeforceDrained, Is.EqualTo(0));
            Assert.That(result.Collapsed, Is.False);
            Assert.That(item.MagicState.PassiveDrainPerMinuteEstimate, Is.EqualTo(0));
        });
    }
}
