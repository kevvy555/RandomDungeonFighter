using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Containers;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Physical;

[TestFixture]
public sealed class CreatureEntityContainerWearTest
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

    private static IReadOnlyDictionary<BodyPartType, BodyPartWearCapability> TorsoWearCaps =>
        new Dictionary<BodyPartType, BodyPartWearCapability>
        {
            [BodyPartType.Torso] = new() { CanWear = true, MaxWearSlots = 6 }
        };

    [Test]
    public void TryWearItemOnFirstAvailableBodyPart_SucceedsOnTorso()
    {
        var storage = new ItemStorageService();
        var bag = BuildWearableBag(storage);
        var character = new Character();
        character.SetBodyParts(new[] { MakeTorso() });
        var equip = new EquipService();
        ArmourPartEquipBinding.ApplyStandardWearLayerResolver(equip);

        Assert.That(
            character.TryWearItemOnFirstAvailableBodyPart(
                bag,
                new[] { BodyPartType.Torso },
                equip,
                TorsoWearCaps,
                "Cloth",
                out var msg),
            Is.True);
        Assert.That(msg, Is.Null);

        var torso = character.BodyParts.First(bp => bp.PartType == BodyPartType.Torso);
        Assert.That(torso.WornItems.Any(w => w.ItemId == bag.ItemId), Is.True);
    }

    [Test]
    public void TryWearItemOnFirstAvailableBodyPart_FailureListsAllowedSlots()
    {
        var storage = new ItemStorageService();
        var bag = BuildWearableBag(storage);
        var character = new Character();
        character.SetBodyParts(new[] { MakeTorso() });
        var torso = character.BodyParts.First(bp => bp.PartType == BodyPartType.Torso);

        for (var i = 0; i < 6; i++)
        {
            torso.WornItems.Add(new WornItemEntry
            {
                ItemId = EntityId.New(),
                ItemPartId = EntityId.New(),
                LayerIndex = i,
                MaterialCategory = "Cloth"
            });
        }

        var equip = new EquipService();
        ArmourPartEquipBinding.ApplyStandardWearLayerResolver(equip);

        Assert.That(
            character.TryWearItemOnFirstAvailableBodyPart(
                bag,
                new[] { BodyPartType.Torso },
                equip,
                TorsoWearCaps,
                "Cloth",
                out var msg),
            Is.False);
        Assert.That(msg, Is.EqualTo("No availible: Torso to wear item on."));
    }

    private static ItemInstance BuildWearableBag(ItemStorageService storage)
    {
        var partId = EntityId.New();
        var bag = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("1"), EntityId.New(), partId)
        {
            Name = "Cloth Bag",
            IsWearable = true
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
}
