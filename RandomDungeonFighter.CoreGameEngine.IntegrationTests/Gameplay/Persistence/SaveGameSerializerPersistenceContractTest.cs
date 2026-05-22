using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Layout;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Objectives;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Storage;
using RandomDungeonFighter.CoreGameEngine.World.Regions;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Gameplay.Persistence;

[TestFixture]
public sealed class SaveGameSerializerPersistenceContractTest
{
    [Test]
    public async Task RoundTrip_FullSession_PreservesControllerAndScenarios()
    {
        var session = await CreatePipelineSessionAsync();
        session.LastControllerSnapshot = new ControllerSnapshot
        {
            SurfaceMode = false,
            SurfaceModeChecked = true,
            UndergroundMode = true,
            SpaceMode = false,
            ZSliceZ = -12.5,
            PlayerX = 4f,
            PlayerY = 6f,
        };

        var bodyId = session.SphereDigStates.Keys.First();
        session.DungeonScenarios.Clear();
        session.DungeonScenarios[new DungeonScenarioKey(bodyId, 0)] = CreateScenario(bodyId, 0, "Lair A");
        session.DungeonScenarios[new DungeonScenarioKey(bodyId, 0)].BossSpawned = true;
        session.DungeonScenarios[new DungeonScenarioKey(bodyId, 0)].RestoreSavedProgress(false, true, "Boss A", 42);

        var sessionDoc = SaveGameSerializer.ToSessionDocument(session);
        var worldDoc = SaveGameSerializer.ToWorldDocument(session);
        var loaded = SaveGameSerializer.FromDocuments(sessionDoc, worldDoc);

        Assert.That(loaded.LastControllerSnapshot, Is.Not.Null);
        Assert.That(loaded.LastControllerSnapshot!.UndergroundMode, Is.True);
        Assert.That(loaded.LastControllerSnapshot.ZSliceZ, Is.EqualTo(-12.5).Within(1e-6));
        Assert.That(loaded.TryGetDungeonScenario(bodyId, 0, out var scenario), Is.True);
        Assert.That(scenario!.BossSpawned, Is.True);
        Assert.That(scenario.BossStrength, Is.EqualTo(42).Within(1e-6));
    }

    [Test]
    public void RoundTrip_PartialVoxelDamage_PreservesMiningProgress()
    {
        var state = new CelestialBodyState();
        state.SetVoxelHp(10, 20, 30, 4.0, 10.0);
        state.SetPendingRemovedVolume(10, 20, 30, 0.002);

        var serializeMethod = typeof(SaveGameSerializer).GetMethod(
            "SerializeCelestialBodyState",
            BindingFlags.NonPublic | BindingFlags.Static);
        var deserializeMethod = typeof(SaveGameSerializer).GetMethod(
            "DeserializeCelestialBodyState",
            BindingFlags.NonPublic | BindingFlags.Static);

        var dto = (CelestialBodyStateDto)serializeMethod!.Invoke(null, [state])!;
        var restored = (CelestialBodyState)deserializeMethod!.Invoke(null, [dto, null!])!;

        Assert.That(restored.TryGetVoxelHp(10, 20, 30, out var hp), Is.True);
        Assert.That(hp.Current, Is.EqualTo(4.0).Within(1e-6));
        Assert.That(hp.Max, Is.EqualTo(10.0).Within(1e-6));
        Assert.That(restored.TryGetPendingRemovedVolume(10, 20, 30, out var pending), Is.True);
        Assert.That(pending, Is.EqualTo(0.002).Within(1e-9));
    }

    [Test]
    public async Task RoundTrip_TwoBodiesSameDungeonIndex_DoNotCollide()
    {
        var session = await CreatePipelineSessionAsync();
        var bodies = session.SphereDigStates.Keys.Take(2).ToList();
        if (bodies.Count < 2)
            Assert.Inconclusive("Need at least two celestial bodies for this test.");

        var bodyA = bodies[0];
        var bodyB = bodies[1];
        session.DungeonScenarios.Clear();
        session.DungeonScenarios[new DungeonScenarioKey(bodyA, 0)] = CreateScenario(bodyA, 0, "A");
        session.DungeonScenarios[new DungeonScenarioKey(bodyB, 0)] = CreateScenario(bodyB, 0, "B");

        var loaded = SaveGameSerializer.FromDocuments(
            SaveGameSerializer.ToSessionDocument(session),
            SaveGameSerializer.ToWorldDocument(session));

        Assert.That(loaded.TryGetDungeonScenario(bodyA, 0, out var a), Is.True);
        Assert.That(loaded.TryGetDungeonScenario(bodyB, 0, out var b), Is.True);
        Assert.That(a!.DungeonName, Is.EqualTo("A"));
        Assert.That(b!.DungeonName, Is.EqualTo("B"));
    }

    [Test]
    public async Task GameSaveService_PersistsTotalGameSeconds_WhenGameTimeServiceWired()
    {
        var gameTime = new GameTimeService(new GameTimeSettings()) { TotalGameSeconds = 1234.5 };
        SessionSaveDocument? captured = null;

        var characterService = CreateCharacterService();
        characterService.SetCurrentCharacter(new Character { Id = EntityId.New(), Name = "Saver" });

        var saveService = new GameSaveService(
            characterService,
            gameTimeService: gameTime,
            saveSessionBundle: (sessionDoc, _, _) =>
            {
                captured = sessionDoc;
                return Task.CompletedTask;
            });

        var session = await CreatePipelineSessionAsync();
        var result = await saveService.SaveAllAsync(session);

        Assert.That(result.Success, Is.True);
        Assert.That(captured!.TotalGameSeconds, Is.EqualTo(1234.5).Within(1e-6));
    }

    private static async Task<GameSession> CreatePipelineSessionAsync()
    {
        var pipeline = new GameStartPipeline(CreateCharacterService());
        var controller = new GenerationController();
        var request = controller.BuildGameStartRequest(EntityId.New(), 42042);
        return await pipeline.ExecuteAsync(request);
    }

    private static CharacterService CreateCharacterService()
    {
        var store = new InMemoryCharacterStore();
        var itemStorage = new ItemStorageService();
        return new CharacterService(store, itemStorage);
    }

    private static DungeonScenario CreateScenario(Guid bodyId, int dungeonIndex, string name)
    {
        var objective = new DungeonObjective(ObjectiveType.KillBoss, 1, "Kill boss");
        objective.Activate();
        return new DungeonScenario(
            bodyId,
            dungeonIndex,
            name,
            DungeonTheme.OrcLair,
            3,
            objective,
            new Dictionary<int, RoomType> { [1] = RoomType.Boss });
    }

    private sealed class InMemoryCharacterStore : ICharacterStore
    {
        private CharactersDocument _doc = new();
        public Task<CharactersDocument> GetAsync(CancellationToken cancellationToken = default) => Task.FromResult(_doc);
        public Task SaveAsync(CharactersDocument doc, CancellationToken cancellationToken = default)
        {
            _doc = doc;
            return Task.CompletedTask;
        }
    }
}
