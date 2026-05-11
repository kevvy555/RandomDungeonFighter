using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Models;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Gameplay.Player;

[TestFixture]
public sealed class PostCombatRosterNormalizationTest
{
    [Test]
    public void Apply_ClearsIsDead_AndClampsHealth()
    {
        var character = new Character
        {
            Id = EntityId.New(),
            Name = "Test",
            IsDead = true,
            MaxHealth = 100f,
            Health = 0f
        };

        PostCombatRosterNormalization.Apply(character);

        Assert.That(character.IsDead, Is.False);
        Assert.That(character.Health, Is.GreaterThan(0f));
        Assert.That(character.Health, Is.LessThanOrEqualTo(character.MaxHealth));
    }
}
