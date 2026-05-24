using System.Linq;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Items.Definitions;

[TestFixture]
public sealed class StubMaterialDefinitionServiceTest
{
    [Test]
    public void GetAllMaterials_returns_seeded_catalog()
    {
        var svc = new StubMaterialDefinitionService();
        var all = svc.GetAllMaterials();

        Assert.That(all, Is.Not.Empty);
        Assert.That(all.Any(m => m.Id.Value == "mat_iron"), Is.True);
        Assert.That(all.Any(m => m.Id.Value == "mat_flesh"), Is.True);
    }

    [Test]
    public void GetMaterialById_known_id_returns_definition()
    {
        var svc = new StubMaterialDefinitionService();
        var mat = svc.GetMaterialById(new DefinitionId("mat_steel"));

        Assert.That(mat, Is.Not.Null);
        Assert.That(mat!.DisplayName, Is.EqualTo("Steel"));
        Assert.That(mat.Category, Is.EqualTo(MaterialCategory.RefinedMetal));
    }

    [Test]
    public void GetMaterialById_unknown_id_returns_null()
    {
        var svc = new StubMaterialDefinitionService();
        var mat = svc.GetMaterialById(new DefinitionId("mat_nonexistent_xyz"));

        Assert.That(mat, Is.Null);
    }

    [Test]
    public void GetAllMaterials_organic_entries_have_positive_density()
    {
        var svc = new StubMaterialDefinitionService();
        var organic = svc.GetAllMaterials().Where(m => m.Category == MaterialCategory.Organic).ToList();

        Assert.That(organic, Is.Not.Empty);
        Assert.That(organic.All(m => m.BaseProps.Density > 0), Is.True);
    }
}
