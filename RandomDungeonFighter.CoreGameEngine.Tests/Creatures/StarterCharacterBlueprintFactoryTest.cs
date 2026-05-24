using System;
using System.IO;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Creatures;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Items.Assembly;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Creatures;

[TestFixture]
public sealed class StarterCharacterBlueprintFactoryTest
{
    private static StubDefinitionStore CreateStubDefinitions()
    {
        var dir = Path.Combine(Path.GetTempPath(), "rdf-starter-bp-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var libPath = Path.Combine(dir, "part-library.json");
        File.WriteAllText(libPath, """{"Version":1,"Parts":[]}""");
        var partSvc = new StubPartDefinitionService(new PartLibraryStorage(libPath));
        return new StubDefinitionStore(partSvc, new StubMaterialDefinitionService());
    }

    [Test]
    public void Create_rolls_stats_within_spawn_profile_bounds_for_human()
    {
        var defs = CreateStubDefinitions();
        var speciesStore = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(speciesStore);
        var spawn = speciesStore.GetSpawnProfile("human");
        var min = spawn.BaseStatMin;
        var max = spawn.BaseStatMax;

        for (var i = 0; i < 40; i++)
        {
            var rng = new Random(i + 901);
            var bp = StarterCharacterBlueprintFactory.Create(speciesStore, CharacterRace.Human, rng, seed: i + 11);
            Assert.That(bp.Strength, Is.InRange((double)min, (double)max), $"Strength roll {i}");
            Assert.That(bp.Dexterity, Is.InRange((double)min, (double)max), $"Dexterity roll {i}");
            Assert.That(bp.Intelligence, Is.InRange((double)min, (double)max), $"Intelligence roll {i}");
        }
    }

    [Test]
    public void Create_selects_weapon_from_catalog()
    {
        var defs = CreateStubDefinitions();
        var speciesStore = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(speciesStore);
        var catalogNames = DefaultWeaponCatalog.GetAllEntries().Select(e => e.DisplayName).ToHashSet(StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < 20; i++)
        {
            var rng = new Random(i + 404);
            var bp = StarterCharacterBlueprintFactory.Create(speciesStore, CharacterRace.Human, rng, seed: i + 77);
            Assert.That(bp.WeaponMode, Is.EqualTo(CreatureWeaponEquipmentMode.Catalog));
            Assert.That(catalogNames, Does.Contain(bp.WeaponArchetypeDisplayName));
            Assert.That(bp.WeaponMaterialId, Is.EqualTo("mat_iron"));
            Assert.That(bp.IncludeStarterBag, Is.True);
        }
    }
}