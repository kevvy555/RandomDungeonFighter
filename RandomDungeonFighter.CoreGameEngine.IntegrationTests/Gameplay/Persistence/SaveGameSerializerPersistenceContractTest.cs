using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Enums;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Layout;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Objectives;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Networking;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Storage;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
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
        Assert.That(loaded.ResumedFromSave, Is.True);
        Assert.That(loaded.TryGetDungeonScenario(bodyId, 0, out var scenario), Is.True);
        Assert.That(scenario!.BossSpawned, Is.True);
        Assert.That(scenario.BossStrength, Is.EqualTo(42).Within(1e-6));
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
    public async Task RoundTrip_DeadMonster_PreservesWorldTilePositionAndDungeonIndex()
    {
        var session = await CreatePipelineSessionAsync();
        var bodyId = session.SphereDigStates.Keys.First();
        var digState = session.SphereDigStates[bodyId];

        digState.DeadMonsters.Clear();
        var corpse = new MonsterInstance
        {
            Id = EntityId.New(),
            SpeciesId = "orc_grunt",
            X = 512.5f,
            Y = 384.25f,
            DepthLevel = 2,
            DungeonIndex = 1,
            State = MonsterState.Dead,
            IsActive = true,
        };
        corpse.DeathState = new DeathState { IsDead = true, FacingAngleAtDeath = 1.2f };
        digState.DeadMonsters.Add(corpse);

        var loaded = SaveGameSerializer.FromDocuments(
            SaveGameSerializer.ToSessionDocument(session),
            SaveGameSerializer.ToWorldDocument(session));

        var loadedBody = loaded.SphereDigStates[bodyId];
        Assert.That(loadedBody.DeadMonsters, Has.Count.EqualTo(1));
        var restored = loadedBody.DeadMonsters[0];
        Assert.That(restored.X, Is.EqualTo(512.5f).Within(1e-3));
        Assert.That(restored.Y, Is.EqualTo(384.25f).Within(1e-3));
        Assert.That(restored.DepthLevel, Is.EqualTo(2));
        Assert.That(restored.DungeonIndex, Is.EqualTo(1));
        Assert.That(restored.State, Is.EqualTo(MonsterState.Dead));
        Assert.That(restored.IsActive, Is.True);
        Assert.That(restored.DeathState, Is.Not.Null);
        Assert.That(restored.DeathState!.IsDead, Is.True);
    }

    [Test]
    public async Task RoundTrip_DungeonLayoutAndFloorEntities_PreservesLayoutLevelsChunksAndCorpses()
    {
        var session = await CreatePipelineSessionAsync();
        var bodyId = session.SphereDigStates.Keys.First();
        var digState = session.SphereDigStates[bodyId];

        Assert.That(digState.DungeonLayout, Is.Not.Null, "Pipeline should generate layout metadata.");

        digState.ResourceChunks.Clear();
        digState.ResourceChunks.Add(new ResourceChunkEntity(
            new DefinitionId("mat_stone"),
            0.1, 0.1, 0.1,
            purity: 1.0,
            yield: 1.0)
        {
            X = 50f,
            Y = 60f,
            Z = -48f,
            IsActive = true,
        });

        digState.DeadMonsters.Clear();
        digState.DeadMonsters.Add(new MonsterInstance
        {
            Id = EntityId.New(),
            SpeciesId = "orc_grunt",
            X = 50f,
            Y = 60f,
            DepthLevel = digState.DungeonLayout!.Levels[0].Index,
            DungeonIndex = digState.DungeonLayout.Levels[0].DungeonIndex,
            State = MonsterState.Dead,
            IsActive = true,
        });

        var loaded = SaveGameSerializer.FromDocuments(
            SaveGameSerializer.ToSessionDocument(session),
            SaveGameSerializer.ToWorldDocument(session));

        var restored = loaded.SphereDigStates[bodyId];
        Assert.That(restored.DungeonLayout, Is.Not.Null);
        Assert.That(restored.DungeonLayout!.Levels, Has.Count.GreaterThan(0));
        Assert.That(restored.ResourceChunks, Has.Count.EqualTo(1));
        Assert.That(restored.DeadMonsters, Has.Count.EqualTo(1));
        Assert.That(restored.DungeonLayout.Levels[0].AbsZ, Is.EqualTo(digState.DungeonLayout.Levels[0].AbsZ));
    }

    [Test]
    public async Task Deserialize_LegacySaveWithoutLayout_RebuildsMinimalLayoutFromChunks()
    {
        var session = await CreatePipelineSessionAsync();
        var bodyId = session.SphereDigStates.Keys.First();
        var digState = session.SphereDigStates[bodyId];
        digState.DungeonLayout = null;
        digState.ResourceChunks.Clear();
        digState.ResourceChunks.Add(new ResourceChunkEntity(
            new DefinitionId("mat_stone"),
            0.1, 0.1, 0.1,
            purity: 1.0,
            yield: 1.0)
        {
            Z = -99f,
            IsActive = true,
        });

        var worldDoc = SaveGameSerializer.ToWorldDocument(session);
        worldDoc.CelestialBodyStates[bodyId.ToString()].DungeonLayout = null;

        var loaded = SaveGameSerializer.FromDocuments(
            SaveGameSerializer.ToSessionDocument(session),
            worldDoc);

        var restored = loaded.SphereDigStates[bodyId];
        Assert.That(restored.DungeonLayout, Is.Not.Null);
        Assert.That(restored.DungeonLayout!.Levels, Has.Count.GreaterThan(0));
        Assert.That(restored.DungeonLayout.Levels.Any(l => l.AbsZ == -99), Is.True);
    }

    [Test]
    public async Task RestoreFromDigState_AfterRoundTrip_PreservesDeadMonsterCount()
    {
        var session = await CreatePipelineSessionAsync();
        var bodyId = session.SphereDigStates.Keys.First();
        var digState = session.SphereDigStates[bodyId];
        digState.DeadMonsters.Clear();
        digState.DeadMonsters.Add(new MonsterInstance
        {
            Id = EntityId.New(),
            SpeciesId = InitialSpeciesData.Human.Id,
            DepthLevel = 0,
            State = MonsterState.Dead,
            IsActive = true,
        });

        var loaded = SaveGameSerializer.FromDocuments(
            SaveGameSerializer.ToSessionDocument(session),
            SaveGameSerializer.ToWorldDocument(session));

        var loadedDig = loaded.SphereDigStates[bodyId];
        var monsterService = CreateMonsterService();
        monsterService.RestoreFromDigState(loadedDig);

        Assert.That(monsterService.DeadMonsters.Count, Is.EqualTo(1));
    }

    [Test]
    public async Task RoundTrip_FloorResourceChunk_PreservesActiveFlagAndPosition()
    {
        var session = await CreatePipelineSessionAsync();
        var bodyId = session.SphereDigStates.Keys.First();
        var digState = session.SphereDigStates[bodyId];
        digState.ResourceChunks.Clear();
        digState.ResourceChunks.Add(new ResourceChunkEntity(
            new DefinitionId("mat_stone"),
            0.1, 0.1, 0.1,
            purity: 1.0,
            yield: 1.0)
        {
            X = 100f,
            Y = 200f,
            Z = -48f,
            IsActive = true,
        });

        var loaded = SaveGameSerializer.FromDocuments(
            SaveGameSerializer.ToSessionDocument(session),
            SaveGameSerializer.ToWorldDocument(session));

        var chunk = loaded.SphereDigStates[bodyId].ResourceChunks.Single();
        Assert.That(chunk.X, Is.EqualTo(100f).Within(1e-3));
        Assert.That(chunk.Y, Is.EqualTo(200f).Within(1e-3));
        Assert.That(chunk.Z, Is.EqualTo(-48f).Within(1e-3));
        Assert.That(chunk.IsActive, Is.True);
    }

    [Test]
    public async Task FirstUpdate_AfterLegacyUndergroundSnapshot_DoesNotInitializeSurfaceMode()
    {
        var session = await CreatePipelineSessionAsync();
        var snapshot = new ControllerSnapshot
        {
            SurfaceMode = false,
            SurfaceModeChecked = false,
            UndergroundMode = true,
            SpaceMode = false,
            ZSliceZ = -3.0,
        };

        var controller = new GameSessionController(session, new MultiplayerManager());
        controller.RestoreSnapshot(snapshot);
        controller.ResumeFromPersistedState();
        session.ResumedFromSave = false;

        controller.Update(InputState.None, 0.016f);

        Assert.That(controller.IsUndergroundMode, Is.True);
        Assert.That(controller.IsSurfaceMode, Is.False);
    }

    [Test]
    public async Task SaveAllAsync_WithPreSaveCapture_PersistsUndergroundControllerState()
    {
        var session = await CreatePipelineSessionAsync();
        session.LastControllerSnapshot = null;

        GameSessionStore.PreSaveCapture = s =>
        {
            s.LastControllerSnapshot = new ControllerSnapshot
            {
                SurfaceMode = false,
                SurfaceModeChecked = true,
                UndergroundMode = true,
                SpaceMode = false,
                ZSliceZ = -7.5,
            };
        };

        try
        {
            SessionSaveDocument? captured = null;
            var characterService = CreateCharacterService();
            characterService.SetCurrentCharacter(new Character { Id = EntityId.New(), Name = "Saver" });

            var saveService = new GameSaveService(
                characterService,
                saveSessionBundle: (sessionDoc, _, _) =>
                {
                    captured = sessionDoc;
                    return Task.CompletedTask;
                });

            var result = await saveService.SaveAllAsync(session);

            Assert.That(result.Success, Is.True);
            Assert.That(captured, Is.Not.Null);
            Assert.That(captured!.ControllerState, Is.Not.Null);
            Assert.That(captured.ControllerState!.UndergroundMode, Is.True);
            Assert.That(captured.ControllerState.ZSliceZ, Is.EqualTo(-7.5).Within(1e-6));
        }
        finally
        {
            GameSessionStore.ClearPreSaveCapture();
        }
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

    private static MonsterService CreateMonsterService()
    {
        var speciesStore = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(speciesStore);
        return new MonsterService(speciesStore, new PersistenceTestDefinitionStore(), seed: 1);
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

    private sealed class PersistenceTestDefinitionStore : IDefinitionStore
    {
        public DefinitionVersion DefinitionVersion => new("v1.0-test");
        public HardLimitsDef Limits => throw new NotImplementedException();
        public MaterialDef GetMaterial(DefinitionId id) =>
            TryGetMaterial(id, out var mat) ? mat : throw new KeyNotFoundException(id.Value);
        public bool TryGetMaterial(DefinitionId id, out MaterialDef material)
        {
            material = new MaterialDef(
                Id: id,
                DisplayName: "Test",
                Category: MaterialCategory.Organic,
                BaseProps: new MaterialProps(1000, 1, 1, 1, 0, 0, 1, 0));
            return true;
        }
        public PartDef GetPart(DefinitionId id) => throw new NotImplementedException();
        public EffectDef GetEffect(DefinitionId id) => throw new NotImplementedException();
        public SkillDef GetSkill(DefinitionId id) => throw new NotImplementedException();
        public ProcessingRecipeDef GetProcessingRecipe(DefinitionId id) => throw new NotImplementedException();
        public ProcessingStationDef GetProcessingStation(DefinitionId id) => throw new NotImplementedException();
        public bool TryGetPart(DefinitionId id, out PartDef part) { part = default!; return false; }
        public bool TryGetEffect(DefinitionId id, out EffectDef effect) { effect = default!; return false; }
        public bool TryGetSkill(DefinitionId id, out SkillDef skill) { skill = default!; return false; }
        public bool TryGetProcessingRecipe(DefinitionId id, out ProcessingRecipeDef recipe) { recipe = default!; return false; }
        public bool TryGetProcessingStation(DefinitionId id, out ProcessingStationDef station) { station = default!; return false; }
        public IReadOnlyList<MaterialDef> GetAllMaterials() => [];
        public IReadOnlyList<PartDef> GetAllParts() => [];
        public IEnumerable<ProcessingRecipeDef> GetRecipesForMaterial(DefinitionId materialId) => [];
        public ProcessingRecipeDef GetRecipeForMaterialAndProcess(DefinitionId materialId, ProcessType processType) =>
            throw new NotImplementedException();
        public IEnumerable<ProcessType> GetAvailableProcessTypesForMaterial(DefinitionId materialId) => [];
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
