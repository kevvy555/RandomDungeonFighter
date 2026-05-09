using System.Collections.Generic;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.CharacterRoster;

[TestFixture]
public sealed class TrainingCharacterNameGeneratorTest
{
    [Test]
    public void GenerateUnique_ReturnsNameNotInExisting()
    {
        var existing = new List<string> { "Alric", "Benton" };
        var rng = new System.Random(12345);

        var name = TrainingCharacterNameGenerator.GenerateUnique("human", rng, existing);

        Assert.That(name, Is.Not.Empty);
        Assert.That(existing, Does.Not.Contain(name));
    }

    [Test]
    public void GenerateUnique_OrcSpecies_ReturnsDistinctFromExisting()
    {
        var existing = new List<string> { "Grak" };
        var rng = new System.Random(999);

        var name = TrainingCharacterNameGenerator.GenerateUnique("orc", rng, existing);

        Assert.That(name, Is.Not.Empty);
        Assert.That(existing, Does.Not.Contain(name));
    }
}
