using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Facade;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Tests.Support;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Items.Facade;

[TestFixture]
public sealed class ItemSystemFacadeTest
{
    [Test]
    public void SaveItemJson_round_trips_item_id()
    {
        var facade = ItemSystemFacadeFactory.CreateDefault();
        var root = EntityId.New();
        var owner = EntityId.New();
        var part = new ItemPartComponent(
            root,
            new DefinitionId("struct_haft_small"),
            new DefinitionId("mat_iron"),
            mq: 50,
            aq: 50,
            Transform3D.Identity,
            new DurabilityState(1.0),
            new InstabilityState(0),
            width: 0.2,
            height: 0.1,
            depth: 0.05);
        var created = facade.CreateEmptyItem(part, new SchemaVersion(1), new DefinitionVersion("test"));
        created.Item.OwnerCharacterId = owner;
        var json = facade.SaveItemJson(created.Item, indented: false);
        var loaded = facade.LoadItemJson(json);

        Assert.Multiple(() =>
        {
            Assert.That(loaded.ItemId, Is.EqualTo(created.Item.ItemId));
            Assert.That(loaded.RootPartId, Is.EqualTo(created.Item.RootPartId));
            Assert.That(loaded.OwnerCharacterId, Is.EqualTo(owner));
            Assert.That(loaded.Parts, Has.Count.EqualTo(1));
        });
    }

    [Test]
    public void Stamina_drain_and_affordance_use_stamina_service()
    {
        var facade = ItemSystemFacadeFactory.CreateDefault();
        var creature = new MinimalCreatureStats(EntityId.New())
        {
            StaminaCurrent = 10,
            StaminaMax = 100,
        };

        Assert.That(facade.CanAffordStamina(creature, 5), Is.True);
        facade.DrainStamina(creature, 5);
        Assert.Multiple(() =>
        {
            Assert.That(creature.StaminaCurrent, Is.EqualTo(5));
            Assert.That(facade.CanAffordStamina(creature, 6), Is.False);
        });
    }

    [Test]
    public void ComputeDerived_returns_stats_for_assembled_item()
    {
        var defs = StubDefinitions.CreateStore();
        var facade = ItemSystemFacadeFactory.CreateDefault();
        var weapon = RandomDungeonFighter.CoreGameEngine.Items.Assembly.DefaultWeaponCatalog.BuildWarPick(
            defs, EntityId.New(), new DefinitionId("mat_iron"));
        Assert.That(weapon, Is.Not.Null);

        var stats = facade.ComputeDerived(weapon!, wielder: null, defs);
        Assert.That(stats.DamagePotential, Is.GreaterThan(0));
    }
}
