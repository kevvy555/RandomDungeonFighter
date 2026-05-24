using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Items.Definitions;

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

    [Test]
    public void GetAllParts_returns_seeded_catalog()
    {
        var svc = new StubPartDefinitionService();
        var parts = svc.GetAllParts();

        Assert.That(parts, Is.Not.Empty);
        Assert.That(parts.Any(p => p.Id.Value == "finish_blade_short"), Is.True);
    }

    [Test]
    public void GetPartById_known_and_unknown_ids()
    {
        var svc = new StubPartDefinitionService();

        var blade = svc.GetPartById("finish_blade_short");
        Assert.That(blade, Is.Not.Null);
        Assert.That(blade!.Category, Is.EqualTo(PartCategory.Finishing));

        Assert.That(svc.GetPartById("part_does_not_exist"), Is.Null);
    }

    [Test]
    public void GetPartsByCategory_filters_structural_and_finishing()
    {
        var svc = new StubPartDefinitionService();

        var structural = svc.GetPartsByCategory(PartCategory.Structural);
        var finishing = svc.GetPartsByCategory(PartCategory.Finishing);

        Assert.That(structural, Is.Not.Empty);
        Assert.That(finishing, Is.Not.Empty);
        Assert.That(structural.All(p => p.Category == PartCategory.Structural), Is.True);
        Assert.That(finishing.Any(p => p.FinishingAssemblyRole == FinishingAssemblyRole.WeaponStriking), Is.True);
    }

    [Test]
    public void GetAllPartDefs_maps_authoring_to_runtime_defs()
    {
        var svc = new StubPartDefinitionService();
        var defs = svc.GetAllPartDefs();

        Assert.That(defs, Is.Not.Empty);
        Assert.That(defs.Any(d => d.Id.Value == "armour_helmet"), Is.True);
    }
}
