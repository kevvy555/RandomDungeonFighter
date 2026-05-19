using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Storage;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Services.World;

[TestFixture]
public sealed class HeldBodyPartPickupTest
{
    private sealed class InMemoryCharacterStore : ICharacterStore
    {
        private CharactersDocument _doc = new();

        public Task<CharactersDocument> GetAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(_doc);

        public Task SaveAsync(CharactersDocument doc, CancellationToken cancellationToken = default)
        {
            _doc = doc;
            return Task.CompletedTask;
        }
    }

    [Test]
    public void TryPickupHeldBodyPart_AddsToCharacterList()
    {
        var store = new InMemoryCharacterStore();
        var characterService = new CharacterService(store, new ItemStorageService());
        var pickup = new WorldItemPickupService(characterService);
        var character = new Character { Id = EntityId.New(), Name = "Hero", Kind = CharacterKind.Player };
        character.SetBodyParts(new[]
        {
            new BodyPartComponent(EntityId.New(), new DefinitionId("mat_flesh"), BodyPartType.Hand, 0.1, 0.1, 0.1)
        });
        characterService.SetCurrentCharacterLocal(character);

        var held = new HeldBodyPart
        {
            ObjectId = EntityId.New(),
            DisplayName = "Severed Hand",
            SpeciesId = "human",
            PrimaryMaterialId = new DefinitionId("mat_flesh"),
            PartType = BodyPartType.Hand,
            PickupMassKg = 1.5,
            Width = 0.1,
            Height = 0.15,
            Depth = 0.05
        };

        var result = pickup.TryPickupHeldBodyPart(character, held);

        Assert.That(result.Success, Is.True);
        Assert.That(character.HeldBodyParts.Count, Is.EqualTo(1));
        Assert.That(character.HeldBodyParts[0].ObjectId, Is.EqualTo(held.ObjectId));
    }

    [Test]
    public void TryDropHeldBodyPart_RemovesFromCharacter_AndAddsPlacedObject()
    {
        var store = new InMemoryCharacterStore();
        var characterService = new CharacterService(store, new ItemStorageService());
        var character = new Character { Id = EntityId.New(), Name = "Hero", Kind = CharacterKind.Player };
        character.AddHeldBodyPart(new HeldBodyPart
        {
            ObjectId = EntityId.New(),
            PartType = BodyPartType.Hand,
            PickupMassKg = 2.0,
            Width = 0.1,
            Height = 0.15,
            Depth = 0.05,
            SpeciesId = "human",
            PrimaryMaterialId = new DefinitionId("mat_flesh")
        });
        characterService.SetCurrentCharacterLocal(character);

        var placed = new List<PlacedObject>();
        var dropService = new WorldDropService(
            new List<DroppedItemEntity>(),
            new List<ResourceChunkEntity>(),
            placed);

        var dropped = characterService.TryDropHeldBodyPartAt(
            0,
            dropService,
            new DropActorContext(10f, 20f, 0, 0, "player"));

        Assert.That(dropped, Is.True);
        Assert.That(character.HeldBodyParts, Is.Empty);
        Assert.That(placed.Count, Is.EqualTo(1));
    }
}
