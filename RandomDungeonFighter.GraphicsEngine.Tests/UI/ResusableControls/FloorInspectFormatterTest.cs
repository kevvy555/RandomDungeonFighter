using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;
using RandomDungeonFighter.CoreGameEngine.Storage;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.GraphicsEngine.UI.ResusableControls;

namespace RandomDungeonFighter.GraphicsEngine.Tests.UI.ResusableControls;

[TestFixture]
public sealed class FloorInspectFormatterTest
{
    private static StubDefinitionStore CreateStubDefinitions()
    {
        var dir = Path.Combine(Path.GetTempPath(), "rdf-floor-inspect-" + Guid.NewGuid().ToString("N"));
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
    public void TryBuildSections_placed_item_returns_part_sections()
    {
        var characterService = new CharacterService(new InMemoryCharacterStore(), new ItemStorageService());
        var digState = new CelestialBodyState();
        var itemId = EntityId.New();
        var rootId = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("v1"), itemId, rootId);
        characterService.ItemStorage.StoreItem(item);

        digState.PlacedObjects.Add(new PlacedObject
        {
            Category = PlacedObjectCategory.Item,
            LinkedItemId = itemId,
            IsActive = true,
            DisplayName = "Test Sword"
        });

        var target = new PickupClickTarget(PickupClickTargetKind.PlacedItem, 0);
        var ok = FloorInspectFormatter.TryBuildSections(
            target, digState, null, characterService, null, out var sections, out var title);

        Assert.That(ok, Is.True);
        Assert.That(title, Is.EqualTo("INSPECT ITEM PARTS"));
        Assert.That(sections, Has.Count.EqualTo(1));
        Assert.That(sections[0].Heading, Is.EqualTo("Item"));
    }

    [Test]
    public void TryBuildSections_placed_item_missing_storage_returns_false()
    {
        var characterService = new CharacterService(new InMemoryCharacterStore(), new ItemStorageService());
        var digState = new CelestialBodyState();
        digState.PlacedObjects.Add(new PlacedObject
        {
            Category = PlacedObjectCategory.Item,
            LinkedItemId = EntityId.New(),
            IsActive = true
        });

        var target = new PickupClickTarget(PickupClickTargetKind.PlacedItem, 0);
        var ok = FloorInspectFormatter.TryBuildSections(
            target, digState, null, characterService, null, out _, out _);

        Assert.That(ok, Is.False);
    }

    [Test]
    public void TryBuildSections_body_part_includes_mass_and_part_type()
    {
        var digState = new CelestialBodyState();
        digState.PlacedObjects.Add(new PlacedObject
        {
            Category = PlacedObjectCategory.BodyPart,
            PartType = nameof(BodyPartType.UpperArm),
            SpeciesId = new DefinitionId("human"),
            MaterialId = new DefinitionId("mat_flesh"),
            Mass = 2.5f,
            DisplayName = "Severed Arm",
            IsActive = true
        });

        var target = new PickupClickTarget(PickupClickTargetKind.PlacedBodyPart, 0);
        var ok = FloorInspectFormatter.TryBuildSections(
            target, digState, null, new CharacterService(new InMemoryCharacterStore(), new ItemStorageService()),
            null, out var sections, out var title);

        Assert.That(ok, Is.True);
        Assert.That(title, Is.EqualTo("INSPECT BODY PART"));
        var labels = sections[0].Lines.Select(l => l.Label).ToList();
        Assert.That(labels, Does.Contain("Part type"));
        Assert.That(sections[0].Lines.First(l => l.Label == "Part type").Value, Is.EqualTo(nameof(BodyPartType.UpperArm)));
    }

    [Test]
    public void TryBuildSections_resource_chunk_includes_volume_and_mass()
    {
        var digState = new CelestialBodyState();
        var chunk = new ResourceChunkEntity(
            new DefinitionId("mat_iron"), 0.2, 0.2, 0.2, purity: 0.9, yield: 0.8)
        {
            Name = "Iron Ore"
        };
        digState.ResourceChunks.Add(chunk);

        var target = new PickupClickTarget(PickupClickTargetKind.ResourceChunk, 0);
        var ok = FloorInspectFormatter.TryBuildSections(
            target, digState, null, new CharacterService(new InMemoryCharacterStore(), new ItemStorageService()),
            null, out var sections, out var title);

        Assert.That(ok, Is.True);
        Assert.That(title, Is.EqualTo("INSPECT RESOURCE"));
        Assert.That(sections[0].Lines.Any(l => l.Label == "Volume"), Is.True);
        Assert.That(sections[0].Lines.Any(l => l.Label == "Mass"), Is.True);
    }

    [Test]
    public void TryBuildSections_corpse_with_key_and_chunk_lists_loot()
    {
        var characterService = new CharacterService(new InMemoryCharacterStore(), new ItemStorageService());
        var keyId = EntityId.New();
        var rootId = EntityId.New();
        var keyItem = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("v1"), keyId, rootId);
        characterService.ItemStorage.StoreItem(keyItem);

        var corpse = new MonsterInstance
        {
            Name = "Goblin",
            SpeciesId = "goblin",
            DepthLevel = 0,
            IsActive = true,
            CarriedKeyId = keyId
        };
        var chunk = new ResourceChunkEntity(
            new DefinitionId("mat_gold"), 0.1, 0.1, 0.1, purity: 1.0, yield: 1.0)
        {
            Name = "Gold Nugget"
        };
        corpse.AddResourceChunk(chunk);

        var speciesStore = new RandomDungeonFighter.CoreGameEngine.Physical.Species.SpeciesDefinitionStore();
        RandomDungeonFighter.CoreGameEngine.Physical.Species.InitialSpeciesData.SeedAll(speciesStore);
        var defs = CreateStubDefinitions();
        var monsters = new MonsterService(speciesStore, defs, seed: 1);
        monsters.LoadDeadMonsters(new[] { corpse });

        var target = new PickupClickTarget(PickupClickTargetKind.Corpse, 0);
        var ok = FloorInspectFormatter.TryBuildSections(
            target, (CelestialBodyState?)null, monsters, characterService, null, out var sections, out var title);

        Assert.That(ok, Is.True);
        Assert.That(title, Is.EqualTo("INSPECT CORPSE LOOT"));
        Assert.That(sections.Count, Is.GreaterThanOrEqualTo(2));
        Assert.That(sections.Any(s => s.Heading.StartsWith("Key", StringComparison.Ordinal)), Is.True);
        Assert.That(sections.Any(s => s.Heading == "Gold Nugget"), Is.True);
    }

    [Test]
    public void TryBuildSections_stale_index_returns_false()
    {
        var digState = new CelestialBodyState();
        var target = new PickupClickTarget(PickupClickTargetKind.PlacedItem, 5);
        var ok = FloorInspectFormatter.TryBuildSections(
            target, digState, null, new CharacterService(new InMemoryCharacterStore(), new ItemStorageService()),
            null, out _, out _);

        Assert.That(ok, Is.False);
    }
}
