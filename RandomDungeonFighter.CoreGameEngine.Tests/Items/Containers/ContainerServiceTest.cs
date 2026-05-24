using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Containers;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Tests.Support;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Items.Containers;

[TestFixture]
public sealed class ContainerServiceTest
{
    [Test]
    public void GetAllContents_resolves_stored_items()
    {
        var storage = new ItemStorageService();
        var sut = new ContainerService(storage);
        var defs = StubDefinitions.CreateStore();
        var stored = BuildItem(defs);
        storage.StoreItem(stored);
        var container = new TestContainer(new[] { stored.ItemId });

        var contents = sut.GetAllContents(container);

        Assert.That(contents, Has.Count.EqualTo(1));
        Assert.That(contents[0].ItemId, Is.EqualTo(stored.ItemId));
    }

    [Test]
    public void GetAllContents_skips_missing_items()
    {
        var storage = new ItemStorageService();
        var sut = new ContainerService(storage);
        var container = new TestContainer(new[] { EntityId.New() });

        var contents = sut.GetAllContents(container);

        Assert.That(contents, Is.Empty);
    }

    private static ItemInstance BuildItem(IDefinitionStore defs)
    {
        var rootId = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), defs.DefinitionVersion, EntityId.New(), rootId);
        item.Parts[rootId] = new ItemPartComponent(
            rootId, new DefinitionId("struct_handle"), new DefinitionId("mat_wood_oak"),
            mq: 50, aq: 50, Transform3D.Identity,
            new DurabilityState(1), new InstabilityState(0), 0.1, 0.1, 0.1);
        return item;
    }

    private sealed class TestContainer : IContainer
    {
        public TestContainer(IEnumerable<EntityId> contents) => Contents = contents.ToList();

        public double TotalMaxVolume => 100;
        public double TotalMaxWeight => 100;
        public double CurrentVolume => 0;
        public double CurrentWeight => 0;
        public IReadOnlyList<EntityId> Contents { get; }

        public bool TryAdd(EntityId itemId, double volume, double weight) => false;
        public bool Remove(EntityId itemId) => false;
    }
}
