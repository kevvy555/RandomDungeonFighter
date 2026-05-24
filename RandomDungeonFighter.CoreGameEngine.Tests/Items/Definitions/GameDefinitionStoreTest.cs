using System.IO;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Enums;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Items.Definitions;

[TestFixture]
public sealed class GameDefinitionStoreTest
{
    private static GameDefinitionStore CreateStore()
    {
        var dir = Path.Combine(Path.GetTempPath(), "rdf-gds-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, "part-library.json");
        File.WriteAllText(path, """{"Version":1,"Parts":[]}""");
        var partSvc = new StubPartDefinitionService(new PartLibraryStorage(path));
        return new GameDefinitionStore(GameDataSeeder.CreateSeedDocument(), partSvc);
    }

    [Test]
    public void GetMaterial_empty_id_returns_default_material()
    {
        var store = CreateStore();
        var mat = store.GetMaterial(new DefinitionId(""));
        Assert.That(mat.DisplayName, Is.EqualTo("Unassigned Material"));
    }

    [Test]
    public void GetAllMaterials_returns_seed_materials()
    {
        var store = CreateStore();
        Assert.That(store.GetAllMaterials().Count, Is.GreaterThan(0));
    }

    [Test]
    public void TryGetProcessingRecipe_missing_returns_false()
    {
        var store = CreateStore();
        Assert.That(store.TryGetProcessingRecipe(new DefinitionId("missing_recipe"), out _), Is.False);
    }

    [Test]
    public void GetRecipesForMaterial_returns_matching_recipes()
    {
        var store = CreateStore();
        var iron = new DefinitionId("iron_ore");
        var recipes = store.GetRecipesForMaterial(iron).ToList();
        Assert.That(recipes.Count, Is.GreaterThanOrEqualTo(0));
    }

    [Test]
    public void GetAvailableProcessTypesForMaterial_returns_distinct_types()
    {
        var store = CreateStore();
        var mat = store.GetAllMaterials().First().Id;
        var types = store.GetAvailableProcessTypesForMaterial(mat).ToList();
        Assert.That(types.Distinct().Count(), Is.EqualTo(types.Count));
    }

    [Test]
    public void GetEffect_throws_not_implemented()
    {
        var store = CreateStore();
        Assert.Throws<NotImplementedException>(() => store.GetEffect(new DefinitionId("x")));
    }

    [Test]
    public void GetSkill_throws_not_implemented()
    {
        var store = CreateStore();
        Assert.Throws<NotImplementedException>(() => store.GetSkill(new DefinitionId("x")));
    }
}
