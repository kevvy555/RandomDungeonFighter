using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Networking;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.Storage;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Gameplay;

public sealed class PhysicalSessionFrameTest
{
    [Test]
    public void PhysicalTickAdvancesClockAndTimersOnceAndPauseStopsMaintenance()
    {
        var character = new Character
        {
            Strength = 12, StaminaCurrent = 10, StaminaMax = 100, StaminaRegenPerSecond = 5,
            LifeforceCurrent = 10, LifeforceMax = 100, LifeforceRegenPerSecond = 2, Essence = 20
        };
        var characters = new CharacterService(new EmptyStore(), new ItemStorageService());
        characters.SetCurrentCharacterLocal(character);
        var config = new SessionConfig(64, 42, 6, RoomCount: 4, MinLevelCount: 1, MaxLevelCount: 1,
            MinDungeonWidth: 1, MaxDungeonWidth: 1, MinDungeonLength: 1, MaxDungeonLength: 1,
            MinDungeonHeight: 1, MaxDungeonHeight: 1, MaxDungeonSegments: 1);
        var session = GameSession.CreateWithSpatial(character.Id, config);
        using var multiplayer = new MultiplayerManager();
        var controller = new GameSessionController(session, multiplayer, characters);
        // A space fixture isolates the real frame owner without requiring the
        // outstanding legacy planar provider conversion.
        controller.RestoreSnapshot(new ControllerSnapshot
        {
            SpaceMode = true, SurfaceModeChecked = true, SpaceX = 100, SpaceY = 100, SpaceZ = 100
        });
        var queries = new WorldVolumeQueries(64, a => new UniformSegmentVolume(a, 64, SegmentTileKind.Space));
        controller.EnablePhysicalMovement(queries);

        var settings = new GameSettings { GameTimeSettings = new GameTimeSettings { GameTimeMultiplier = 10 } };
        var clock = new GameTimeService(settings.GameTimeSettings);
        var frame = new PhysicalSessionFrame(clock, settings, characters,
            new DerivedStatsService(new MaterialAggregationService()), null);
        var timer = new DeathTimer { RemainingGameSeconds = 15, Cause = "Test" };
        new DeathTimerService().AddTimer(character, timer);
        frame.Advance(controller, InputState.None, 0, 1);
        Assert.That(clock.TotalGameSeconds, Is.EqualTo(10));
        Assert.That(timer.RemainingGameSeconds, Is.EqualTo(5));
        Assert.That(character.MaxCarryMass, Is.EqualTo(60));
        Assert.That(character.StaminaCurrent, Is.EqualTo(15));
        Assert.That(character.LifeforceCurrent, Is.EqualTo(12));

        clock.IsPaused = true;
        frame.Advance(controller, InputState.None, 0, 1);
        Assert.That(clock.TotalGameSeconds, Is.EqualTo(10));
        Assert.That(clock.DeltaGameTime, Is.Zero);
        Assert.That(timer.RemainingGameSeconds, Is.EqualTo(5));
        Assert.That(character.LifeforceCurrent, Is.EqualTo(12));

        clock.IsPaused = false;
        frame.Advance(controller, InputState.None, 0, 1, swingCooldownSeconds: .1f);
        Assert.That(clock.TotalGameSeconds, Is.EqualTo(20));
        Assert.That(character.IsDead, Is.True);
        Assert.That(character.DeathState!.DeathGameTime,Is.EqualTo(20));
        Assert.That(character.DeathState.CauseOfDeath,Is.EqualTo("Test"));
        Assert.That(character.DeathState.ActiveTimers,Is.Empty);
        Assert.That(character.LifeforceCurrent, Is.EqualTo(12));
        Assert.That(controller.IsPlaying, Is.False);
        frame.Advance(controller, InputState.None, 0, 1);
        Assert.That(clock.TotalGameSeconds, Is.EqualTo(20));
        Assert.That(clock.DeltaGameTime, Is.Zero);
        Assert.That(character.DeathState.DeathGameTime, Is.EqualTo(20));
    }

    [Test]
    public void SessionAttachmentRestoresRuntimeBeforeFirstTickAndKeepsSameSessionState()
    {
        var character=new Character();
        var characters=new CharacterService(new EmptyStore(),new ItemStorageService());
        characters.SetCurrentCharacterLocal(character);
        var settings=new GameSettings();
        var clock=new GameTimeService(settings.GameTimeSettings);
        var frame=new PhysicalSessionFrame(clock,settings,characters,
            new DerivedStatsService(new MaterialAggregationService()),null);
        var config=new SessionConfig(64,42,6,RoomCount:1,MinRoomCount:0,MinDungeonLevels:1,MaxDungeonLevels:1)
            {UseConnectedPhysicalStairs=true};
        var session=GameSession.CreateOnCelestialBody(character.Id,config,1,1);
        session.SavedPhysicalRuntime=new PhysicalRuntimeSave{RewardRandomState=123};
        frame.AttachSession(session);
        frame.CaptureRuntime(session);
        Assert.That(session.SavedPhysicalRuntime!.RewardRandomState,Is.EqualTo(123UL));
        Assert.That(clock.TotalGameSeconds,Is.Zero);
        session.SavedPhysicalRuntime.RewardRandomState=456;
        frame.AttachSession(session);
        frame.CaptureRuntime(session);
        Assert.That(session.SavedPhysicalRuntime!.RewardRandomState,Is.EqualTo(123UL));
        var next=GameSession.CreateOnCelestialBody(character.Id,config with{Seed=99},1,1);
        frame.AttachSession(next);
        frame.CaptureRuntime(next);
        Assert.That(next.SavedPhysicalRuntime!.RewardRandomState,Is.EqualTo(99UL));
    }

    [Test]
    public void FailedRuntimeAttachmentCanBeRetriedWithoutCapturingPartialState()
    {
        var character = new Character();
        var characters = new CharacterService(new EmptyStore(), new ItemStorageService());
        characters.SetCurrentCharacterLocal(character);
        var settings = new GameSettings();
        var frame = new PhysicalSessionFrame(new GameTimeService(settings.GameTimeSettings),
            settings, characters, new DerivedStatsService(new MaterialAggregationService()), null);
        var config = new SessionConfig(64, 42, 6, RoomCount: 1, MinRoomCount: 0,
            MinDungeonLevels: 1, MaxDungeonLevels: 1) { UseConnectedPhysicalStairs = true };
        var session = GameSession.CreateOnCelestialBody(character.Id, config, 1, 1);
        var invalid = new PhysicalRuntimeSave { RewardRandomState = 123 };
        invalid.ScrapCleanupDays.Add(Guid.Empty, -1);
        session.SavedPhysicalRuntime = invalid;

        Assert.Throws<InvalidDataException>(() => frame.AttachSession(session));
        Assert.Throws<InvalidDataException>(() => frame.CaptureRuntime(session));
        Assert.That(session.SavedPhysicalRuntime, Is.SameAs(invalid));

        session.SavedPhysicalRuntime = new PhysicalRuntimeSave { RewardRandomState = 456 };
        frame.AttachSession(session);
        frame.CaptureRuntime(session);
        Assert.That(session.SavedPhysicalRuntime!.RewardRandomState, Is.EqualTo(456UL));
    }

    private sealed class EmptyStore : ICharacterStore
    {
        public Task<CharactersDocument> GetAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(new CharactersDocument());
        public Task SaveAsync(CharactersDocument document, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }
}
