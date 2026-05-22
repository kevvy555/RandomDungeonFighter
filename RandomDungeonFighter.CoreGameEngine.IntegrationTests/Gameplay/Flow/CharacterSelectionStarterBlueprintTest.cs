using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using RandomDungeonFighter.CoreGameEngine.Creatures;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;
using RandomDungeonFighter.CoreGameEngine.Storage;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Gameplay.Flow;

[TestFixture]
public sealed class CharacterSelectionStarterBlueprintTest
{
    private static StubDefinitionStore CreateStubDefinitions()
    {
        var dir = Path.Combine(Path.GetTempPath(), "rdf-sel-ctrl-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var libPath = Path.Combine(dir, "part-library.json");
        File.WriteAllText(libPath, """{"Version":1,"Parts":[]}""");
        var partSvc = new StubPartDefinitionService(new PartLibraryStorage(libPath));
        return new StubDefinitionStore(partSvc, new StubMaterialDefinitionService());
    }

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
    public async Task CreateCharacterFromCreatureBlueprintAsync_with_catalog_weapon_seeds_cloth_bag_and_mining_pick()
    {
        var store = new InMemoryCharacterStore();
        var defs = CreateStubDefinitions();
        var speciesStore = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(speciesStore);
        var itemStorage = new ItemStorageService();
        var characterService = new CharacterService(store, itemStorage, defs);
        await itemStorage.LoadAsync();

        var controller = new CharacterSelectionController(store, characterService, defs, speciesStore);
        await controller.LoadCharactersAsync();

        var rng = new Random(555);
        var bp = StarterCharacterBlueprintFactory.Create(speciesStore, CharacterRace.Human, rng, seed: 999);
        var ok = await controller.CreateCharacterFromCreatureBlueprintAsync("StarterHero", bp, 999, CharacterClass.Warrior, false);

        Assert.That(ok, Is.True);
        var character = characterService.GetCurrentCharacter();
        Assert.That(character, Is.Not.Null);
        Assert.That(character!.MainHandItemId, Is.Not.Null);

        var items = itemStorage.GetItemsForCharacter(character.Id).ToList();
        var hasClothBag = items.Any(i =>
            i.Parts.Values.Any(p => p.DefinitionId.Value == StarterLoadoutItems.ClothBagPartId));
        Assert.That(hasClothBag, Is.True, "Expected starter cloth bag in inventory.");

        var finishingWeaponish = items.Count(i =>
            i.Parts.Values.Any(p => p.DefinitionId.Value.StartsWith("finish_", StringComparison.Ordinal)));
        Assert.That(finishingWeaponish, Is.EqualTo(4),
            "Expected catalog weapon in inventory plus three starter mining picks.");

        var miningPickCount = items.Count(i =>
            i.Parts.Values.Any(p => p.DefinitionId.Value.StartsWith("finish_pick_head", StringComparison.Ordinal)));
        Assert.That(miningPickCount, Is.EqualTo(3), "Expected small, medium, and large starter mining picks.");

        var hasMiningPickSmall = items.Any(i =>
            i.Parts.Values.Any(p => p.DefinitionId.Value == StarterLoadoutItems.StarterMiningPickFinishPartIdSmall) &&
            i.Parts.Values.Any(p => p.DefinitionId.Value == StarterLoadoutItems.StarterMiningPickStructPartHaftSmallId) &&
            i.Name == StarterLoadoutItems.StarterMiningPickDisplayNameSmall);
        Assert.That(hasMiningPickSmall, Is.True, "Expected small starter mining pick in inventory.");
    }
}