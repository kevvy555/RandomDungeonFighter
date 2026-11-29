using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Gameplay;

public sealed class CharacterCarryStateTest
{
    [Test]
    public void HeldAndOwnedItemCountOnceAndResourceMassIsIncluded()
    {
        var character = new Character { Strength = 10 };
        character.SetBodyParts(new[] { new BodyPartComponent(EntityId.New(), new("Hand"),
            BodyPartType.Hand, .1, .1, .1) });
        var held = EntityId.New();
        var owned = EntityId.New();
        character.AddOwnedItem(held);
        character.AddOwnedItem(owned);
        character.TryHoldItem(held);
        var chunk = new ResourceChunkEntity(new("mat_iron"), 1, 1, 1, 1, 1, _ => 3);
        character.AddResourceChunk(chunk);
        CharacterCarryState.RefreshMass(character, id => id == held ? 5 : id == owned ? 7 : null);
        Assert.That(character.MaxCarryMass, Is.EqualTo(50));
        Assert.That(character.CurrentCarryMass, Is.EqualTo(15).Within(.0001));
        character.RemoveOwnedItem(owned);
        CharacterCarryState.RefreshMass(character, id => id == held ? 5 : null);
        Assert.That(character.CurrentCarryMass, Is.EqualTo(8).Within(.0001));
    }
}
