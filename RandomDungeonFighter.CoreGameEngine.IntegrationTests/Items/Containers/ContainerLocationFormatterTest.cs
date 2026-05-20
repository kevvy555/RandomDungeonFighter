using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Containers;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Items.Containers;

[TestFixture]
public sealed class ContainerLocationFormatterTest
{
    private static BodyPartComponent MakeTorso() =>
        new(
            EntityId.New(),
            new DefinitionId("bp_torso"),
            BodyPartType.Torso,
            width: 0.5,
            height: 0.6,
            depth: 0.35,
            densityResolver: _ => 1.0);

    [Test]
    public void FormatContainerLocation_ReturnsContainerNameWhenItemInWornBag()
    {
        var storage = new ItemStorageService();
        var character = new Character();
        character.SetBodyParts(new[] { MakeTorso() });
        var bag = BuildBag(storage, "Cloth Bag");
        var key = BuildNamedItem(storage, "Key");

        var torso = character.BodyParts.First(bp => bp.PartType == BodyPartType.Torso);
        var equip = new EquipService();
        ArmourPartEquipBinding.ApplyStandardWearLayerResolver(equip);
        var wearCaps = new Dictionary<BodyPartType, BodyPartWearCapability>
        {
            [BodyPartType.Torso] = new() { CanWear = true, MaxWearSlots = 6 }
        };
        var wearResult = equip.Equip(
            torso,
            bag.ItemId,
            bag.RootPartId,
            "Cloth",
            wearCaps);
        Assert.That(wearResult.Success, Is.True);

        bag.Parts[bag.RootPartId].Compartment!.Contents.Add(key.ItemId);
        character.AddOwnedItem(bag.ItemId);
        character.AddOwnedItem(key.ItemId);

        var label = ContainerLocationFormatter.FormatContainerLocation(
            character, key.ItemId, storage, definitionStore: null);

        Assert.That(label, Is.EqualTo("Cloth Bag"));
    }

    [Test]
    public void GetContainerCapacity_ReturnsUsedAndMaxLitres()
    {
        var storage = new ItemStorageService();
        var bag = BuildBag(storage, "Bag");
        bag.Parts[bag.RootPartId].Compartment!.CurrentVolume = 1.5;
        bag.Parts[bag.RootPartId].Compartment!.MaxVolume = 5.0;

        var (used, max) = ContainerLocationFormatter.GetContainerCapacity(bag, storage);
        Assert.That(used, Is.EqualTo(1.5).Within(1e-6));
        Assert.That(max, Is.EqualTo(5.0).Within(1e-6));
    }

    private static ItemInstance BuildBag(ItemStorageService storage, string name)
    {
        var partId = EntityId.New();
        var bag = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("1"), EntityId.New(), partId)
        {
            Name = name
        };
        bag.Parts[partId] = new ItemPartComponent(
            partId,
            new DefinitionId("container_cloth_bag"),
            new DefinitionId("mat_cloth"),
            mq: 50,
            aq: 50,
            Transform3D.Identity,
            new DurabilityState(1.0),
            new InstabilityState(0),
            width: 0.2,
            height: 0.22,
            depth: 0.1);
        bag.Parts[partId].Compartment = new Compartment
        {
            SourcePartId = partId,
            MaxVolume = 5,
            MaxWeight = 6
        };
        storage.StoreItem(bag);
        return bag;
    }

    private static ItemInstance BuildNamedItem(ItemStorageService storage, string name)
    {
        var partId = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("1"), EntityId.New(), partId)
        {
            Name = name
        };
        storage.StoreItem(item);
        return item;
    }
}
