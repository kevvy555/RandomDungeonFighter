using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Services.World;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Services.World;

[TestFixture]
public sealed class CorpseDecayServiceTest
{
    [Test]
    public void Update_when_rot_disabled_leaves_fresh_stage()
    {
        var gameTime = new GameTimeService(new GameTimeSettings());
        gameTime.TotalGameSeconds = 1_000_000;
        var settings = new GameSettings
        {
            CorpseSettings = new CorpseSettings { CanCorpsesRot = false }
        };
        var sut = new CorpseDecayService(gameTime, settings);
        var death = new DeathState { IsDead = true, DeathGameTime = 0, Stage = DecayStage.Fresh };
        var creature = new CreatureEntity { DeathState = death };

        sut.Update(new[] { creature });

        Assert.That(death.Stage, Is.EqualTo(DecayStage.Fresh));
    }

    [Test]
    public void Advance_after_fresh_threshold_becomes_rotten()
    {
        var gameTime = new GameTimeService(new GameTimeSettings());
        var settings = new GameSettings
        {
            CorpseSettings = new CorpseSettings
            {
                CanCorpsesRot = true,
                FreshToRottenGameDays = 1.0,
                RottenToSkeletonGameDays = 10.0
            }
        };
        var sut = new CorpseDecayService(gameTime, settings);
        gameTime.TotalGameSeconds = 86_500;
        var death = new DeathState { IsDead = true, DeathGameTime = 0, Stage = DecayStage.Fresh };

        sut.Advance(death);

        Assert.That(death.Stage, Is.EqualTo(DecayStage.Rotten));
    }

    [Test]
    public void Advance_skeleton_stage_is_terminal()
    {
        var gameTime = new GameTimeService(new GameTimeSettings());
        gameTime.TotalGameSeconds = 999_999;
        var settings = new GameSettings { CorpseSettings = new CorpseSettings { CanCorpsesRot = true } };
        var sut = new CorpseDecayService(gameTime, settings);
        var death = new DeathState { IsDead = true, DeathGameTime = 0, Stage = DecayStage.Skeleton };

        sut.Advance(death);

        Assert.That(death.Stage, Is.EqualTo(DecayStage.Skeleton));
    }
}
