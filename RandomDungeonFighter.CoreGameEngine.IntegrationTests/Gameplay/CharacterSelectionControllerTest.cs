using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Mapping;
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

    [Test]
    public async Task FailedEditPreservesSelectionAndCurrentProfile()
    {
        var (controller, service, store, first, _) = await SetupProfiles();
        store.Fail = true;
        Assert.That(await controller.UpdateSelectedCharacterAsync("Changed", CharacterRace.Dwarf, CharacterClass.Wizard), Is.False);
        Assert.That(controller.SelectedCharacter!.Name, Is.EqualTo(first.Name));
        Assert.That(service.CurrentCharacter!.Name, Is.EqualTo(first.Name));
        Assert.That(controller.SelectedCharacter.Race, Is.EqualTo(first.Race));
    }

    [Test]
    public async Task SuccessfulEditPersistsCurrentIdentityAndUpdatesLiveProfile()
    {
        var (controller, service, store, first, _) = await SetupProfiles();
        Assert.That(await controller.UpdateSelectedCharacterAsync(" Changed ", CharacterRace.Elf, CharacterClass.Wizard), Is.True);
        Assert.That(store.Document.CurrentCharacterId, Is.EqualTo(first.Id.Value));
        Assert.That(store.Document.Characters[0].Name, Is.EqualTo("Changed"));
        Assert.That(service.CurrentCharacter!.Name, Is.EqualTo("Changed"));
    }

    [Test]
    public async Task FailedDeleteLeavesSelectedAndCurrentProfileIntact()
    {
        var (controller, service, store, first, _) = await SetupProfiles();
        store.Fail = true;
        Assert.That(await controller.DeleteSelectedCharacterAsync(), Is.False);
        Assert.That(controller.Characters.Count, Is.EqualTo(2));
        Assert.That(controller.SelectedCharacter!.Id, Is.EqualTo(first.Id));
        Assert.That(service.CurrentCharacter!.Id, Is.EqualTo(first.Id));
    }

    [Test]
    public async Task DeletingCurrentPersistsReplacementBeforePublishing()
    {
        var (controller, service, store, _, second) = await SetupProfiles();
        Assert.That(await controller.DeleteSelectedCharacterAsync(), Is.True);
        Assert.That(controller.Characters.Count, Is.EqualTo(1));
        Assert.That(store.Document.CurrentCharacterId, Is.EqualTo(second.Id.Value));
        Assert.That(service.CurrentCharacter!.Id, Is.EqualTo(second.Id));
        Assert.That(controller.SelectedCharacter, Is.Null);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task CreationPublishesOnlyPersistedCompleteProfile(bool fail)
    {
        var temp = Path.Combine(Path.GetTempPath(), "rdf-character-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        try
        {
            var parts = new StubPartDefinitionService(new PartLibraryStorage(Path.Combine(temp, "parts.json")));
            var definitions = new StubDefinitionStore(parts, new StubMaterialDefinitionService());
            var species = new SpeciesDefinitionStore();
            InitialSpeciesData.SeedAll(species);
            var old = new Character { Id = EntityId.New(), Name = "Previous" };
            var store = new RecordingStore
            {
                Fail = fail,
                Document = new CharactersDocument { CurrentCharacterId = old.Id.Value, Characters = new() { old.ToDto() } }
            };
            var items = new ItemStorageService();
            var service = new CharacterService(store, items);
            service.SetCurrentCharacterLocal(old);
            var controller = new CharacterSelectionController(store, service, definitions, species);
            await controller.LoadCharactersAsync();
            controller.CreateNewCharacter();

            Assert.That(await controller.CreateCharacterAsync("New", CharacterRace.Human, CharacterClass.Warrior, true), Is.EqualTo(!fail));
            if (fail)
            {
                Assert.That(controller.Characters.Count, Is.EqualTo(1));
                Assert.That(controller.SelectedCharacter, Is.Null);
                Assert.That(service.CurrentCharacter, Is.SameAs(old));
                Assert.That(store.Document.CurrentCharacterId, Is.EqualTo(old.Id.Value));
                Assert.That(items.GetAll(), Is.Empty);
            }
            else
            {
                var created = controller.SelectedCharacter!;
                Assert.That(controller.Characters.Count, Is.EqualTo(2));
                Assert.That(service.CurrentCharacter, Is.SameAs(created));
                Assert.That(store.Document.CurrentCharacterId, Is.EqualTo(created.Id.Value));
                Assert.That(created.ResourceChunks.Count, Is.EqualTo(10));
                Assert.That(created.MainHandItemId, Is.Not.Null);
                Assert.That(items.GetItem(created.MainHandItemId!.Value)!.OwnerCharacterId, Is.EqualTo(created.Id));
                Assert.That(store.Document.Characters[1].Inventory.ResourceChunks.Count, Is.EqualTo(10));
            }
        }
        finally { Directory.Delete(temp, recursive: true); }
    }

    private static async Task<(CharacterSelectionController, CharacterService, RecordingStore, Character, Character)> SetupProfiles()
    {
        var first = new Character { Id = EntityId.New(), Name = "First", Race = CharacterRace.Human };
        var second = new Character { Id = EntityId.New(), Name = "Second" };
        var store = new RecordingStore
        {
            Document = new CharactersDocument
            {
                CurrentCharacterId = first.Id.Value,
                Characters = new() { first.ToDto(), second.ToDto() }
            }
        };
        var service = new CharacterService(store, new ItemStorageService());
        service.SetCurrentCharacterLocal(first);
        var controller = new CharacterSelectionController(store, service, null!, new SpeciesDefinitionStore());
        await controller.LoadCharactersAsync();
        controller.SelectCharacter(0);
        return (controller, service, store, first, second);
    }

    private sealed class RecordingStore : ICharacterStore
    {
        public int Saves { get; private set; }
        public bool Fail { get; set; }
        public CharactersDocument Document { get; set; } = new();
        public Task<CharactersDocument> GetAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(Document);
        public Task SaveAsync(CharactersDocument doc, CancellationToken cancellationToken = default)
        {
            if (Fail) throw new InvalidOperationException("Write failed");
            Document = doc;
            Saves++;
            return Task.CompletedTask;
        }
    }
}
