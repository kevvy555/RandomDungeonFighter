using RandomDungeonFighter.CoreGameEngine.Arena;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Monsters;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Arena;

public sealed class ArenaFightLifecycleTest
{
    [Test]
    public void VictoryRemainsTerminalAfterSubsequentChanges()
    {
        var player=new Character();var monster=new MonsterInstance();
        var fight=new ArenaFightLifecycle(new ArenaConfig(),player,new[]{monster});
        Assert.That(fight.Evaluate(),Is.Null);
        monster.IsDead=true;
        Assert.That(fight.Evaluate(),Is.EqualTo("VICTORY"));
        player.IsDead=true;
        Assert.That(fight.Evaluate(),Is.EqualTo("VICTORY"));
        Assert.That(fight.Abandon(),Is.EqualTo("VICTORY"));
    }

    [Test]
    public void AbandonedFightNeverBecomesVictoryOrDefeat()
    {
        var player=new Character();var monster=new MonsterInstance();
        var fight=new ArenaFightLifecycle(new ArenaConfig(),player,new[]{monster});
        Assert.That(fight.Abandon(),Is.EqualTo("ABANDONED"));
        monster.IsDead=true;player.IsDead=true;
        Assert.That(fight.Evaluate(),Is.EqualTo("ABANDONED"));
    }

    [TestCase(ArenaSeedMode.Reuse,42)]
    [TestCase(ArenaSeedMode.Increment,43)]
    public void RepeatChangesOnlySeedAsConfigured(ArenaSeedMode mode,int expected)
    {
        var config=new ArenaConfig(Seed:42,SeedMode:mode,MonsterCount:5,PlayerStrength:17);
        var fight=new ArenaFightLifecycle(config,new Character(),Array.Empty<MonsterInstance>());
        Assert.That(fight.NextConfig(),Is.EqualTo(config with{Seed=expected}));
        Assert.That(fight.Config,Is.EqualTo(config));
    }
}
