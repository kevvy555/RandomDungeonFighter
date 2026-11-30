using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Storage;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Gameplay;

public sealed class CharacterSelectionControllerTest
{
    [TestCase(CharacterRace.Human, "human")]
    [TestCase(CharacterRace.Elf, "elf")]
    [TestCase(CharacterRace.Dwarf, "dwarf")]
    public void AnatomyPreviewDoesNotPublishOrPersistCharacter(CharacterRace race, string speciesId)
    {
        var store = new RecordingStore();
        var service = new CharacterService(store, new ItemStorageService());
        var species = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(species);
        // The canonical generator supports absent material definitions for isolated tests.
        var controller = new CharacterSelectionController(store, service, null!, species);
        var draft = controller.CreateNewCharacter();
        var preview = controller.CreateAnatomyPreview(race);
        Assert.That(preview.SpeciesId, Is.EqualTo(speciesId));
        Assert.That(preview.BodyParts, Is.Not.Empty);
        Assert.That(controller.Characters, Is.Empty);
        Assert.That(controller.SelectedCharacter, Is.Null);
        Assert.That(controller.GetDraftForSelection(), Is.EqualTo(draft));
        Assert.That(service.CurrentCharacter, Is.Null);
        Assert.That(store.Saves, Is.Zero);
    }

    private sealed class RecordingStore : ICharacterStore
    {
        public int Saves { get; private set; }
        public Task<CharactersDocument> GetAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(new CharactersDocument());
        public Task SaveAsync(CharactersDocument doc, CancellationToken cancellationToken = default)
        {
            Saves++;
            return Task.CompletedTask;
        }
    }
}
