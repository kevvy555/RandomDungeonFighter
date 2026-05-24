using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Tests.Support;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Items.Definitions;

[TestFixture]
public sealed class GameDataSeederTest
{
    [Test]
    public void CreateSeedDocument_ContainsNonEmptyMaterialsRecipesAndStations()
    {
        var doc = GameDataSeeder.CreateSeedDocument();

        Assert.Multiple(() =>
        {
            Assert.That(doc.Materials, Is.Not.Empty);
            Assert.That(doc.Recipes, Is.Not.Empty);
            Assert.That(doc.Stations, Is.Not.Empty);
            Assert.That(doc.HardLimits, Is.Not.Null);
        });
    }

    [Test]
    public void CreateSeedDocument_PairsWithBootstrapPartsAndSpeciesCatalogs()
    {
        var doc = GameDataSeeder.CreateSeedDocument();
        var parts = StubDefinitions.CreateStore().GetAllParts();
        var speciesStore = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(speciesStore);

        Assert.Multiple(() =>
        {
            Assert.That(doc.Materials.Count, Is.GreaterThan(5));
            Assert.That(parts, Is.Not.Empty);
            Assert.That(speciesStore.AllSpecies, Is.Not.Empty);
            Assert.That(speciesStore.HasSpecies(InitialSpeciesData.Human.Definition.SpeciesId), Is.True);
        });
    }

    [Test]
    public void CreateSeedDocument_materials_include_iron_ore_and_structural_categories()
    {
        var doc = GameDataSeeder.CreateSeedDocument();
        var ids = doc.Materials.Select(m => m.Id.Value).ToHashSet();
        Assert.That(ids, Does.Contain("mat_iron_ore"));
        Assert.That(ids, Does.Contain("mat_iron"));
        Assert.That(doc.Materials.Any(m => m.StructuralSwatchSprites is { Count: > 0 }), Is.True);
    }

    [Test]
    public void CreateSeedDocument_recipes_reference_known_materials()
    {
        var doc = GameDataSeeder.CreateSeedDocument();
        var materialIds = doc.Materials.Select(m => m.Id).ToHashSet();
        foreach (var recipe in doc.Recipes)
            Assert.That(materialIds, Does.Contain(recipe.InputMaterialId));
    }

    [Test]
    public void CreateSeedDocument_material_ids_are_unique()
    {
        var doc = GameDataSeeder.CreateSeedDocument();
        var ids = doc.Materials.Select(m => m.Id.Value).ToList();
        Assert.That(ids, Is.Unique);
    }

    [Test]
    public void CreateSeedDocument_station_ids_are_unique()
    {
        var doc = GameDataSeeder.CreateSeedDocument();
        var ids = doc.Stations.Select(s => s.Id.Value).ToList();
        Assert.That(ids, Is.Unique);
    }

    [Test]
    public void CreateSeedDocument_refined_metals_have_structural_swatches()
    {
        var doc = GameDataSeeder.CreateSeedDocument();
        var iron = doc.Materials.First(m => m.Id.Value == "mat_iron");
        var steel = doc.Materials.First(m => m.Id.Value == "mat_steel");
        Assert.Multiple(() =>
        {
            Assert.That(iron.StructuralSwatchSprites, Is.Not.Null.And.Not.Empty);
            Assert.That(steel.StructuralSwatchSprites, Is.Not.Null.And.Not.Empty);
        });
    }

    [Test]
    public void CreateSeedDocument_hard_limits_has_positive_mass_ceiling()
    {
        var doc = GameDataSeeder.CreateSeedDocument();
        Assert.That(doc.HardLimits!.MaxItemMass, Is.GreaterThan(0));
    }
}
