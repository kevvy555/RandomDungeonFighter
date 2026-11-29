using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.Godot.Game.Application;

namespace RandomDungeonFighter.Godot.Tests.Application;

public sealed class GameDataCatalogTest
{
    [Test]
    public void ExistingMaterialValuesArePreservedWhileMissingSeedIdsAreAdded()
    {
        var seed = GameDataSeeder.CreateSeedDocument();
        var customised = seed.Materials.First() with { DisplayName = "Custom material" };
        var document = new GameDefinitionsDocument { Materials = new() { customised } };

        GameDataCatalog.AddMissingDefinitions(document, seed);
        GameDataCatalog.AddMissingDefinitions(document, seed);

        Assert.That(document.Materials.Count, Is.EqualTo(seed.Materials.Count));
        Assert.That(document.Materials.Single(x => x.Id == customised.Id), Is.EqualTo(customised));
        Assert.That(document.Recipes.Count, Is.EqualTo(seed.Recipes.Count));
        Assert.That(document.Stations.Count, Is.EqualTo(seed.Stations.Count));
        Assert.That(document.HardLimits, Is.Not.Null);
    }

    [Test]
    public void MissingPackagedDataFailsBeforeCreatingDefinitions()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Assert.Throws<DirectoryNotFoundException>(() => GameDataCatalog.Open(path, Path.Combine(path, "missing")));
        Assert.That(Directory.Exists(path), Is.False);
    }
}
