using RandomDungeonFighter.CoreGameEngine.Commands;
using RandomDungeonFighter.CoreGameEngine.Commands.Handlers;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Commands;

public sealed class EquipmentCommandHandlerTest
{
    private static BodyPartComponent Hand(bool severed = false)
        => new(EntityId.New(), new DefinitionId("Hand"), BodyPartType.Hand, .1, .1, .1) { IsSevered = severed };

    [Test]
    public void UnownedItemCannotReplaceHeldItem()
    {
        var c = new Character { Id = EntityId.New() };
        var hand = Hand();
        var held = EntityId.New();
        hand.HeldItemId = held;
        c.SetBodyParts(new[] { hand });
        c.AddOwnedItem(held);
        var result = new EquipmentCommandHandler(_ => c).HandleEquip(new(c.Id, EntityId.New()));
        Assert.That(result.Success, Is.False);
        Assert.That(c.MainHandItemId, Is.EqualTo(held));
    }

    [Test]
    public void SeveredHandCannotHoldNewItem()
    {
        var c = new Character { Id = EntityId.New() };
        c.SetBodyParts(new[] { Hand(true) });
        var id = EntityId.New();
        c.AddOwnedItem(id);
        var result = new EquipmentCommandHandler(_ => c).HandleEquip(new(c.Id, id));
        Assert.That(result.Success, Is.False);
        Assert.That(c.MainHandItemId, Is.Null);
    }

    [Test]
    public void ReholdingItemDoesNotFillAnotherHand()
    {
        var c = new Character();
        var first = Hand();
        var second = Hand();
        c.SetBodyParts(new[] { first, second });
        var id = EntityId.New();
        Assert.That(c.TryHoldItem(id), Is.True);
        Assert.That(c.TryHoldItem(id), Is.True);
        Assert.That(second.HeldItemId, Is.Null);
    }
}
