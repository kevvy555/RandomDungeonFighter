using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Containers;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Services.Characters;

[TestFixture]
public sealed class ItemStorageServiceTest
{
    private sealed class TestContainer : IContainer
    {
        private readonly List<EntityId> _contents = new();

        public double TotalMaxVolume { get; } = 100;
        public double TotalMaxWeight { get; } = 100;
        public double CurrentVolume { get; private set; }
        public double CurrentWeight { get; private set; }
        public IReadOnlyList<EntityId> Contents => _contents;

        public bool TryAdd(EntityId itemId, double volume, double weight)
        {
            if (CurrentVolume + volume > TotalMaxVolume || CurrentWeight + weight > TotalMaxWeight)
                return false;

            _contents.Add(itemId);
            CurrentVolume += volume;
            CurrentWeight += weight;
            return true;
        }

        public bool Remove(EntityId itemId)
        {
            if (!_contents.Remove(itemId))
                return false;

            CurrentVolume = 0;
            CurrentWeight = 0;
            return true;
        }
    }

    [Test]
    public void GetItemsForCharacter_returns_only_matching_owner()
    {
        var owner = EntityId.New();
        var other = EntityId.New();
        var service = new ItemStorageService();
        var owned = MakeItem(owner);
        var foreign = MakeItem(other);
        service.StoreItem(owned);
        service.StoreItem(foreign);

        var items = service.GetItemsForCharacter(owner);

        Assert.That(items, Has.Count.EqualTo(1));
        Assert.That(items[0].ItemId, Is.EqualTo(owned.ItemId));
    }

    [Test]
    public void Store_adds_item_to_container_and_storage_index()
    {
        var service = new ItemStorageService();
        var container = new TestContainer();
        var item = MakeItem(EntityId.New());

        Assert.That(service.Store(container, item), Is.True);
        Assert.That(service.GetItem(item.ItemId), Is.SameAs(item));
        Assert.That(container.Contents, Does.Contain(item.ItemId));
    }

    [Test]
    public void Remove_removes_from_container_and_storage()
    {
        var service = new ItemStorageService();
        var container = new TestContainer();
        var item = MakeItem(EntityId.New());
        service.Store(container, item);

        Assert.That(service.Remove(container, item.ItemId.Value), Is.True);
        Assert.That(service.GetItem(item.ItemId), Is.Null);
    }

    private static ItemInstance MakeItem(EntityId owner)
    {
        var root = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("v1"), EntityId.New(), root)
        {
            OwnerCharacterId = owner,
        };
        item.Parts[root] = new ItemPartComponent(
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
        return item;
    }
}
