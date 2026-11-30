using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Containers;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Services;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Items.Containers;

public sealed class ContainerServiceTest
{
    private static ItemInstance MakeItem(double? capacity = null, double maxWeight = 10)
    {
        var part = new ItemPartComponent(EntityId.New(), new("part"), new("mat_iron"), 50, 50,
            Transform3D.Identity, new DurabilityState(1), new InstabilityState(0), .1, .1, .1, _ => 100);
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("1.0"), EntityId.New(), part.PartId);
        item.Parts.Add(part.PartId, part);
        if (capacity.HasValue) part.Compartment = new Compartment
        {
            SourcePartId = part.PartId, MaxVolume = capacity.Value, MaxWeight = maxWeight
        };
        return item;
    }

    private static Character Carrier(ItemInstance bag)
    {
        var character = new Character();
        character.SetBodyParts(new[] { new BodyPartComponent(EntityId.New(), new("Hand"), BodyPartType.Hand, .1, .1, .1) });
        Assert.That(character.TryHoldItem(bag.ItemId), Is.True);
        return character;
    }

    [TestCase(.5, 1)]
    [TestCase(2, .05)]
    public void RejectsInsufficientVolumeOrWeight(double volume, double weight)
    {
        var store = new ItemStorageService();
        var bag = MakeItem(volume, weight);
        store.StoreItem(bag);
        var compartment = bag.Parts[bag.RootPartId].Compartment!;
        Assert.That(new ContainerService(store).TryStoreInCarriedCompartment(Carrier(bag), MakeItem()), Is.False);
        Assert.That(compartment.Contents, Is.Empty);
        Assert.That(compartment.CurrentVolume, Is.Zero);
        Assert.That(compartment.CurrentWeight, Is.Zero);
    }

    [Test]
    public void RepeatedStoreAndDetachPreserveIdentityAndCapacity()
    {
        var store = new ItemStorageService();
        var bag = MakeItem(2);
        var item = MakeItem();
        store.StoreItem(bag);
        var character = Carrier(bag);
        var service = new ContainerService(store);
        var compartment = bag.Parts[bag.RootPartId].Compartment!;
        Assert.That(service.TryStoreInCarriedCompartment(character, item), Is.True);
        Assert.That(service.TryStoreInCarriedCompartment(character, item), Is.True);
        Assert.That(compartment.Contents, Has.Count.EqualTo(1));
        Assert.That(compartment.CurrentVolume, Is.EqualTo(1).Within(1e-9));
        Assert.That(compartment.CurrentWeight, Is.EqualTo(.1).Within(1e-9));
        Assert.That(service.TryDetachFromCarriedCompartment(character, item), Is.True);
        Assert.That(service.TryDetachFromCarriedCompartment(character, item), Is.False);
        Assert.That(compartment.Contents, Is.Empty);
        Assert.That(compartment.CurrentWeight, Is.Zero.Within(1e-9));
        Assert.That(compartment.CurrentVolume, Is.Zero.Within(1e-9));
        Assert.That(store.GetItem(item.ItemId), Is.SameAs(item));
    }

    [Test]
    public void NestedRemovalUpdatesAllAncestorWeights()
    {
        var store = new ItemStorageService();
        var outer = MakeItem(10);
        var inner = MakeItem(5);
        var leaf = MakeItem();
        var outerCompartment = outer.Parts[outer.RootPartId].Compartment!;
        var innerCompartment = inner.Parts[inner.RootPartId].Compartment!;
        outerCompartment.Contents.Add(inner.ItemId);
        outerCompartment.CurrentVolume = 1;
        outerCompartment.CurrentWeight = .2;
        innerCompartment.Contents.Add(leaf.ItemId);
        innerCompartment.CurrentVolume = 1;
        innerCompartment.CurrentWeight = .1;
        store.StoreItems(new[] { outer, inner, leaf });
        var service = new ContainerService(store);
        Assert.That(service.TryDetachFromCarriedCompartment(Carrier(outer), leaf), Is.True);
        Assert.That(innerCompartment.Contents, Is.Empty);
        Assert.That(innerCompartment.CurrentVolume, Is.Zero.Within(1e-9));
        Assert.That(innerCompartment.CurrentWeight, Is.Zero.Within(1e-9));
        Assert.That(outerCompartment.CurrentVolume, Is.EqualTo(1));
        Assert.That(outerCompartment.CurrentWeight, Is.EqualTo(.1).Within(1e-9));
        Assert.That(outerCompartment.Contents, Does.Contain(inner.ItemId));
    }

    [Test]
    public void InvalidTreesAndSelfInsertionAreRejected()
    {
        var store = new ItemStorageService();
        var bag = MakeItem(10);
        store.StoreItem(bag);
        var service = new ContainerService(store);
        var character = Carrier(bag);
        Assert.That(service.TryStoreInCarriedCompartment(character, bag), Is.False);
        var item = MakeItem(10);
        store.StoreItem(item);
        var compartment = item.Parts[item.RootPartId].Compartment!;
        compartment.Contents.Add(item.ItemId);
        Assert.That(service.TryGetItemTree(item, out _), Is.False);
        compartment.Contents.Clear();
        compartment.Contents.Add(EntityId.New());
        Assert.That(service.TryGetItemTree(item, out _), Is.False);
        Assert.That(service.TryStoreInCarriedCompartment(character, item), Is.False);
    }
}
