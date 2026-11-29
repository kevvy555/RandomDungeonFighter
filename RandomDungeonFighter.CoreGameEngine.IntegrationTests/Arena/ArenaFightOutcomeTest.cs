using RandomDungeonFighter.CoreGameEngine.Arena;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Monsters;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Arena;

public sealed class ArenaFightOutcomeTest
{
    [Test]
    public void MissingOpponentCollectionDoesNotEndFight()
        => Assert.That(ArenaFightOutcome.Evaluate(null, null), Is.Null);

    [Test]
    public void NoRemainingOpponentsIsVictory()
        => Assert.That(ArenaFightOutcome.Evaluate(null, Array.Empty<MonsterInstance>()), Is.EqualTo("VICTORY"));

    [Test]
    public void PlayerDeathTakesPrecedenceOverVictory()
        => Assert.That(ArenaFightOutcome.Evaluate(new Character { IsDead = true },
            Array.Empty<MonsterInstance>()), Is.EqualTo("DEFEAT"));
}
