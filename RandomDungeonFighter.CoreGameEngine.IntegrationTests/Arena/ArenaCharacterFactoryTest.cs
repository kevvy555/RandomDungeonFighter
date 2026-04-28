using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Arena;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Services;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Arena;

[TestFixture]
public sealed class ArenaCharacterFactoryTest
{
    private static StubDefinitionStore CreateStubDefinitions()
    {
        var dir = Path.Combine(Path.GetTempPath(), "rdf-arena-defs-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var libPath = Path.Combine(dir, "part-library.json");
        File.WriteAllText(libPath, """{"Version":1,"Parts":[]}""");
        var partSvc = new StubPartDefinitionService(new PartLibraryStorage(libPath));
        return new StubDefinitionStore(partSvc, new StubMaterialDefinitionService());
    }

    [Test]
    public void CreatePlayer_WithArmour_AssignsCoverageDurabilityAboveTinyFloor()
    {
        var defs = CreateStubDefinitions();
        var speciesStore = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(speciesStore);
        var storage = new ItemStorageService();
        var equip = new EquipService();
        var factory = new ArenaCharacterFactory(speciesStore, defs, storage, equip);

        var config = new ArenaConfig(
            Seed: 42,
            PlayerLoadout: new PlayerLoadoutBlueprint(SpeciesId: "human", Armour: ArenaArmourConfig.FullPlate),
            MonsterCount: 0);

        var player = factory.CreatePlayer(config, EntityId.New());
        var wornItems = storage.GetItemsForCharacter(player.Id)
            .Where(i => i.IsWearable && i.ArmourCoverage is { Count: > 0 })
            .ToList();

        Assert.That(wornItems, Is.Not.Empty);
        Assert.That(
            wornItems.SelectMany(i => i.ArmourCoverage!).Any(c => c.MaxDurability > 1.0f),
            Is.True,
            "Arena-generated armour should have practical durability scale, not just near-zero floor values.");
    }

    [Test]
    public void ApplyRosterPlayerArenaLoadout_EquipsArmourFromConfig()
    {
        var defs = CreateStubDefinitions();
        var speciesStore = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(speciesStore);
        var storage = new ItemStorageService();
        var equip = new EquipService();
        var factory = new ArenaCharacterFactory(speciesStore, defs, storage, equip);

        var baseConfig = new ArenaConfig(
            Seed: 7,
            PlayerLoadout: new PlayerLoadoutBlueprint(SpeciesId: "human", Armour: ArenaArmourConfig.None),
            MonsterCount: 0);

        var player = factory.CreatePlayer(baseConfig, EntityId.New());
        Assert.That(storage.GetItemsForCharacter(player.Id).Count(i => i.IsWearable), Is.EqualTo(0));

        var withArmour = baseConfig with
        {
            PlayerLoadout = new PlayerLoadoutBlueprint(SpeciesId: "human", Armour: ArenaArmourConfig.FullPlate)
        };

        factory.ApplyRosterPlayerArenaLoadout(player, withArmour);

        var worn = storage.GetItemsForCharacter(player.Id)
            .Where(i => i.IsWearable)
            .ToList();

        Assert.That(worn, Is.Not.Empty);
    }

    [Test]
    public void ApplyRosterPlayerArenaLoadout_ReplacesArmourWithoutDuplicateOwnedWearables()
    {
        var defs = CreateStubDefinitions();
        var speciesStore = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(speciesStore);
        var storage = new ItemStorageService();
        var equip = new EquipService();
        var factory = new ArenaCharacterFactory(speciesStore, defs, storage, equip);

        var torsoOnlyArmour = new ArenaArmourConfig(LayerSelections: new Dictionary<string, ArenaArmourLayerSelection>(StringComparer.Ordinal)
        {
            [ArenaArmourConfig.BuildSelectionKey(BodyPartType.Torso, null)] = new ArenaArmourLayerSelection(
                Cloth: true,
                Leather: true,
                Metal: true)
        });

        var config = new ArenaConfig(
            Seed: 101,
            PlayerLoadout: new PlayerLoadoutBlueprint(SpeciesId: "human", Armour: torsoOnlyArmour),
            MonsterCount: 0);

        var player = factory.CreatePlayer(config, EntityId.New());

        static int CountWearableOwnedIds(Character character, ItemStorageService s) =>
            character.OwnedItemIds.Count(id => s.GetItem(id) is { IsWearable: true });

        var afterCreate = CountWearableOwnedIds(player, storage);
        Assert.That(afterCreate, Is.EqualTo(3), "Torso cloth + leather + metal should be three wearable item IDs.");

        factory.ApplyRosterPlayerArenaLoadout(player, config);

        var afterReapply = CountWearableOwnedIds(player, storage);
        Assert.That(
            afterReapply,
            Is.EqualTo(afterCreate),
            "Re-applying the same arena loadout must not leave the old armour in OwnedItemIds alongside new pieces.");

        foreach (var id in player.OwnedItemIds)
        {
            var item = storage.GetItem(id);
            if (item is { IsWearable: true })
                Assert.That(item.OwnerCharacterId, Is.EqualTo(player.Id));
        }
    }
}
