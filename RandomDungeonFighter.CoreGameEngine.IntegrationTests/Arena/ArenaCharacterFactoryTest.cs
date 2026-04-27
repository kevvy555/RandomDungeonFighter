using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Arena;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Services;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Arena;

[TestFixture]
public sealed class ArenaCharacterFactoryTest
{
    [Test]
    public void CreatePlayer_WithArmour_AssignsCoverageDurabilityAboveTinyFloor()
    {
        var defs = new StubDefinitionStore(new StubPartDefinitionService(), new StubMaterialDefinitionService());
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
        var defs = new StubDefinitionStore(new StubPartDefinitionService(), new StubMaterialDefinitionService());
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
}
