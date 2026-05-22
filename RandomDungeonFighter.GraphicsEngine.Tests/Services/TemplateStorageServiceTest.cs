using RandomDungeonFighter.GraphicsEngine.Services;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services;

[TestFixture]
public sealed class TemplateStorageServiceTest
{
    [Test]
    public void SaveTemplate_replaces_existing_name_case_insensitive()
    {
        var storage = new TemplateStorageService();
        storage.SaveTemplate(new ItemTemplate { Name = "Sword", ManufacturingQuality = 1f });
        storage.SaveTemplate(new ItemTemplate { Name = "sword", ManufacturingQuality = 9f });

        var loaded = storage.GetTemplate("SWORD");

        Assert.That(loaded, Is.Not.Null);
        Assert.That(loaded!.ManufacturingQuality, Is.EqualTo(9f));
        Assert.That(storage.GetAllTemplates(), Has.Count.EqualTo(1));
    }

    [Test]
    public void DeleteTemplate_removes_by_name()
    {
        var storage = new TemplateStorageService();
        storage.SaveTemplate(new ItemTemplate { Name = "Axe" });

        storage.DeleteTemplate("axe");

        Assert.That(storage.TemplateExists("Axe"), Is.False);
    }
}
