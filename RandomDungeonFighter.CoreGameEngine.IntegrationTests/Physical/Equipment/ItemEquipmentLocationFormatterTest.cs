using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Physical.Equipment;

[TestFixture]
public sealed class ItemEquipmentLocationFormatterTest
{
    private static BodyPartComponent MakePart(EntityId id, BodyPartType type, int sideIndex)
    {
        return new BodyPartComponent(
            id,
            new DefinitionId("bp_test"),
            type,
            width: 0.1,
            height: 0.1,
            depth: 0.1,
            densityResolver: _ => 1.0)
        {
            SideIndex = sideIndex
        };
    }

    [Test]
    public void FormatLocations_WornOnOnePart_ReturnsPartTypeName()
    {
        var itemId = EntityId.New();
        var head = MakePart(EntityId.New(), BodyPartType.Head, 0);
        head.WornItems.Add(new WornItemEntry
        {
            ItemId = itemId,
            ItemPartId = EntityId.New(),
            LayerIndex = 0,
            MaterialCategory = "Metal"
        });

        var creature = new Character();
        creature.SetBodyParts(new[] { head });

        var s = ItemEquipmentLocationFormatter.FormatLocations(creature, itemId);
        Assert.That(s, Is.EqualTo("Head"));
    }

    [Test]
    public void FormatLocations_WornOnTwoParts_ReturnsSortedCommaSeparated()
    {
        var itemId = EntityId.New();
        var torso = MakePart(EntityId.New(), BodyPartType.Torso, 0);
        torso.WornItems.Add(new WornItemEntry
        {
            ItemId = itemId,
            ItemPartId = EntityId.New(),
            LayerIndex = 0,
            MaterialCategory = "Metal"
        });

        var head = MakePart(EntityId.New(), BodyPartType.Head, 0);
        head.WornItems.Add(new WornItemEntry
        {
            ItemId = itemId,
            ItemPartId = EntityId.New(),
            LayerIndex = 0,
            MaterialCategory = "Metal"
        });

        var creature = new Character();
        creature.SetBodyParts(new[] { torso, head });

        var s = ItemEquipmentLocationFormatter.FormatLocations(creature, itemId);
        Assert.That(s, Is.EqualTo("Head, Torso"));
    }

    [Test]
    public void FormatLocations_HeldInOneHand_ReturnsHand()
    {
        var itemId = EntityId.New();
        var hand = MakePart(EntityId.New(), BodyPartType.Hand, 0);
        hand.HeldItemId = itemId;

        var creature = new Character();
        creature.SetBodyParts(new[] { hand });

        var s = ItemEquipmentLocationFormatter.FormatLocations(creature, itemId);
        Assert.That(s, Is.EqualTo("Hand"));
    }

    [Test]
    public void FormatLocations_TwoHandsSameItem_DisambiguatesWithSideSuffix()
    {
        var itemId = EntityId.New();
        var hand0 = MakePart(EntityId.New(), BodyPartType.Hand, 0);
        hand0.HeldItemId = itemId;
        var hand1 = MakePart(EntityId.New(), BodyPartType.Hand, 1);
        hand1.HeldItemId = itemId;

        var creature = new Character();
        creature.SetBodyParts(new[] { hand0, hand1 });

        var s = ItemEquipmentLocationFormatter.FormatLocations(creature, itemId);
        Assert.That(s, Is.EqualTo("Hand 1, Hand 2"));
    }

    [Test]
    public void FormatLocations_NotEquipped_ReturnsNull()
    {
        var itemId = EntityId.New();
        var hand = MakePart(EntityId.New(), BodyPartType.Hand, 0);
        hand.HeldItemId = EntityId.New();

        var creature = new Character();
        creature.SetBodyParts(new[] { hand });

        var s = ItemEquipmentLocationFormatter.FormatLocations(creature, itemId);
        Assert.That(s, Is.Null);
    }
}
