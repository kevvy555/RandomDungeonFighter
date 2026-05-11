using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Items.Definitions;

[TestFixture]
public sealed class StubPartDefinitionServiceTest
{
    [Test]
    public void Constructor_EmptyLibrary_SeedsPartsWithSpriteAssetPathsInPersistedJson()
    {
        var dir = Path.Combine(Path.GetTempPath(), "rdf-partlib-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, "part-library.json");
        File.WriteAllText(path, """{"Version":1,"Parts":[]}""");

        _ = new StubPartDefinitionService(new PartLibraryStorage(path));

        Assert.That(File.Exists(path), Is.True);
        var json = File.ReadAllText(path);
        using var doc = JsonDocument.Parse(json);
        var parts = doc.RootElement.GetProperty("Parts");
        var helmet = parts.EnumerateArray().First(p =>
            p.GetProperty("Id").GetString() == "armour_helmet");
        Assert.That(
            helmet.GetProperty("SpriteAssetPath").GetString(),
            Is.EqualTo("Images/Items/Parts/Structural/Iron"));
        Assert.That(
            helmet.GetProperty("StructuralAssemblyRole").GetString(),
            Is.EqualTo("WearableArmour"));

        var shortBlade = parts.EnumerateArray().First(p =>
            p.GetProperty("Id").GetString() == "finish_blade_short");
        Assert.That(
            shortBlade.GetProperty("FinishingAssemblyRole").GetString(),
            Is.EqualTo("WeaponStriking"));
    }
}
