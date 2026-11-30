using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Items.Processing;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;
using RandomDungeonFighter.CoreGameEngine.Services;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Gameplay;

public sealed class DungeonFrameMaintenanceTest
{
    [Test]
    public void SwingCooldownBlocksBothResourceRegenerationPaths()
    {
        var character = new Character
        {
            StaminaCurrent = 10, StaminaMax = 100, StaminaRegenPerSecond = 5,
            LifeforceCurrent = 10, LifeforceMax = 100, LifeforceRegenPerSecond = 2,
            Essence = 20
        };
        var maintenance = new DungeonFrameMaintenance();

        maintenance.RegenerateAfterSwing(character, 0.1f, 1f);
        Assert.That(character.StaminaCurrent, Is.EqualTo(10));
        Assert.That(character.LifeforceCurrent, Is.EqualTo(10));

        maintenance.RegenerateAfterSwing(character, 0f, 1f);
        Assert.That(character.StaminaCurrent, Is.EqualTo(15));
        Assert.That(character.LifeforceCurrent, Is.EqualTo(12));
        Assert.That(character.Essence, Is.EqualTo(18));
    }

    [Test]
    public void DeathTimersUseScaledGameTimeNotRealDelta()
    {
        var creature = new Character();
        var clock = new GameTimeService(new GameTimeSettings { GameTimeMultiplier = 10 });
        var timers = new DeathTimerService();
        var timer = new DeathTimer { RemainingGameSeconds = 15, Cause = "Test" };
        timers.AddTimer(creature, timer);
        var maintenance = new DungeonFrameMaintenance();
        clock.Update(1);
        maintenance.CompleteFrame(clock, timers, null, null, new[] { creature }, null, null);
        Assert.That(timer.RemainingGameSeconds, Is.EqualTo(5));
        clock.Update(1);
        maintenance.CompleteFrame(clock, timers, null, null, new[] { creature }, null, null);
        Assert.That(creature.DeathState!.IsDead, Is.True);
    }
    [Test]
    public void ScrapCleanupRunsForBothBodiesWhenVisitedOnSameGameDay()
    {
        var settings=new GameSettings{ScrapCleanupGameSeconds=10};
        var clock=new GameTimeService(new GameTimeSettings()){TotalGameSeconds=86400};
        var cleanup=new ScrapCleanupService(clock,settings);
        var maintenance=new DungeonFrameMaintenance();
        var first=new CelestialBodyState();var second=new CelestialBodyState();
        foreach(var body in new[]{first,second})
        {
            body.PlacedObjects.Add(new PlacedObject{ObjectId=Guid.NewGuid(),IsScrap=true,GameSecondsCreated=0});
            body.PlacedObjects.Add(new PlacedObject{ObjectId=Guid.NewGuid(),IsScrap=false,GameSecondsCreated=0});
            maintenance.CompleteFrame(clock,null,null,cleanup,null,null,body);
            Assert.That(body.PlacedObjects,Has.Count.EqualTo(1));
            Assert.That(body.PlacedObjects.Single().IsScrap,Is.False);
        }
    }

    [Test]
    public void DecayCatchesUpFromAbsoluteDeathTimeOnlyWhenEnabled()
    {
        var settings=new GameSettings{CorpseSettings=new CorpseSettings{
            CanCorpsesRot=false,FreshToRottenGameDays=1,RottenToSkeletonGameDays=2}};
        var clock=new GameTimeService(new GameTimeSettings()){TotalGameSeconds=4*86400};
        var decay=new CorpseDecayService(clock,settings);
        var corpse=new Character{IsDead=true,DeathState=new DeathState{IsDead=true,DeathGameTime=0}};
        var maintenance=new DungeonFrameMaintenance();
        maintenance.CompleteFrame(clock,null,decay,null,null,new[]{corpse},null);
        Assert.That(corpse.DeathState.Stage,Is.EqualTo(DecayStage.Fresh));
        settings.CorpseSettings.CanCorpsesRot=true;
        maintenance.CompleteFrame(clock,null,decay,null,null,new[]{corpse},null);
        Assert.That(corpse.DeathState.Stage,Is.EqualTo(DecayStage.Skeleton));
    }
}
