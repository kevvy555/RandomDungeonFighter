using RandomDungeonFighter.DAL.Models.Requirements;
using RandomDungeonFighter.DAL.Repositories;
using RandomDungeonFighter.DAL.Tests.Support;

namespace RandomDungeonFighter.DAL.Tests.Repositories;

[TestFixture]
public sealed class JsonFileRequirementsRepositoryTest
{
    [Test]
    public async Task LoadAsync_missing_file_seeds_empty_document()
    {
        using var temp = new TempDirectoryFixture();
        var repo = new JsonFileRequirementsRepository(temp.Path);

        var doc = await repo.LoadAsync();

        Assert.That(doc.RootSections, Is.Empty);
        Assert.That(File.Exists(Path.Combine(DalTestPaths.AppDataFolder(temp.Path), "requirements.json")), Is.True);
    }

    [Test]
    public async Task RestoreSeedAsync_creates_store_file()
    {
        using var temp = new TempDirectoryFixture();
        var repo = new JsonFileRequirementsRepository(temp.Path);

        await repo.RestoreSeedAsync();

        Assert.That(File.Exists(Path.Combine(DalTestPaths.AppDataFolder(temp.Path), "requirements.json")), Is.True);
    }

    [Test]
    public async Task SaveAsync_round_trips_section()
    {
        using var temp = new TempDirectoryFixture();
        var repo = new JsonFileRequirementsRepository(temp.Path);
        var sectionId = Guid.NewGuid();
        var doc = new RequirementsDocument
        {
            RootSections =
            [
                new SectionNode { Id = sectionId, Title = "Combat", Code = "COMBAT" }
            ]
        };

        await repo.SaveAsync(doc);
        var loaded = await repo.LoadAsync();

        Assert.Multiple(() =>
        {
            Assert.That(loaded.RootSections, Has.Count.EqualTo(1));
            Assert.That(loaded.RootSections[0].Id, Is.EqualTo(sectionId));
            Assert.That(loaded.RootSections[0].Title, Is.EqualTo("Combat"));
        });
    }
}
