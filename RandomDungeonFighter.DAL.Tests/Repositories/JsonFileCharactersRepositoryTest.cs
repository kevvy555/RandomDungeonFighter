using RandomDungeonFighter.DAL.Models.Characters;
using RandomDungeonFighter.DAL.Repositories;
using RandomDungeonFighter.DAL.Tests.Support;

namespace RandomDungeonFighter.DAL.Tests.Repositories;

[TestFixture]
public sealed class JsonFileCharactersRepositoryTest
{
    [Test]
    public async Task LoadAsync_missing_file_returns_empty_document()
    {
        using var temp = new TempDirectoryFixture();
        var repo = new JsonFileCharactersRepository(temp.Path);

        var doc = await repo.LoadAsync();

        Assert.That(doc.Characters, Is.Empty);
    }

    [Test]
    public async Task SaveAsync_round_trips_characters()
    {
        using var temp = new TempDirectoryFixture();
        var repo = new JsonFileCharactersRepository(temp.Path);
        var id = Guid.NewGuid();
        var original = new CharactersDocument
        {
            Characters = [new Character { Id = id, Name = "TestHero" }]
        };

        await repo.SaveAsync(original);
        var loaded = await repo.LoadAsync();

        Assert.Multiple(() =>
        {
            Assert.That(loaded.Characters, Has.Count.EqualTo(1));
            Assert.That(loaded.Characters[0].Id, Is.EqualTo(id));
            Assert.That(loaded.Characters[0].Name, Is.EqualTo("TestHero"));
        });
    }
}
