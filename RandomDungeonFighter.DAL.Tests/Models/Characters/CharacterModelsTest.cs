using System.Text.Json;
using RandomDungeonFighter.DAL.Models.Characters;

namespace RandomDungeonFighter.DAL.Tests.Models.Characters;

[TestFixture]
public sealed class CharacterModelsTest
{
    [Test]
    public void CharactersDocument_round_trips_through_json()
    {
        var doc = new CharactersDocument
        {
            Characters =
            [
                new Character { Id = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"), Name = "Hero" }
            ]
        };

        var json = JsonSerializer.Serialize(doc);
        var restored = JsonSerializer.Deserialize<CharactersDocument>(json);

        Assert.Multiple(() =>
        {
            Assert.That(restored, Is.Not.Null);
            Assert.That(restored!.Characters, Has.Count.EqualTo(1));
            Assert.That(restored.Characters[0].Name, Is.EqualTo("Hero"));
            Assert.That(restored.Characters[0].Id, Is.EqualTo(doc.Characters[0].Id));
        });
    }
}
