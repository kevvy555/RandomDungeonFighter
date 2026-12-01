using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Networking;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Storage;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.DAL.Storage;
using RandomDungeonFighter.Godot.Game.Application;

namespace RandomDungeonFighter.Godot.Tests.Application;

public sealed class PhysicalSaveBindingTest
{
    [Test]
    public async Task TerminalProfileIsPersistedAndEarlierWorldCannotResurrectCharacter()
    {
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            var storage = new DesktopStorageClient(directory, failOnReadError: true);
            var characters = new CharacterService(new LocalCharacterStore(storage), new ItemStorageService(new LocalItemStore(storage)));
            var player = new Character { Name = "Campaign" };
            characters.SetCurrentCharacterLocal(player);
            var config = new SessionConfig(16, 42, 6, RoomCount: 1, MinRoomCount: 0,
                MinDungeonLevels: 1, MaxDungeonLevels: 1) { UseConnectedPhysicalStairs = true };
            var session = GameSession.CreateOnCelestialBody(player.Id, config, 1, 1);
            session.LastControllerSnapshot = new ControllerSnapshot
            {
                Physical = new(session.World.Player.Position, PhysicalMovementContext.Space, null, 0, 0, 0, 0, 0)
            };
            var doc = PhysicalSaveMapper.Capture(session, player, Array.Empty<ItemInstance>(), 0);
            await storage.SavePhysicalAsync(doc);
            using var network = new MultiplayerManager();
            var binding = new PhysicalSaveBinding(storage, new GameSaveService(characters),
                new SessionBinding(characters, network), characters);

            player.IsDead = true;
            var saved = await binding.PersistDeathAsync(default);
            Assert.That(saved.Success, Is.True);
            Assert.That(saved.CharacterSaved, Is.True);
            Assert.That((await characters.GetAllAsync()).Single().IsDead, Is.True);

            characters.SetCurrentCharacterLocal(null);
            Assert.ThrowsAsync<InvalidDataException>(async () => await binding.LoadAsync(default));
            Assert.That(characters.CurrentCharacter, Is.Null);
            Assert.That((await storage.LoadPhysicalSaveAsync())!.GenerationId, Is.EqualTo(doc.GenerationId));
            await storage.SaveCharactersAsync(new CharactersDocument());
            Assert.ThrowsAsync<InvalidDataException>(async () => await binding.LoadAsync(default));
            Assert.That(characters.CurrentCharacter, Is.Null);
            Assert.That((await storage.LoadPhysicalSaveAsync())!.GenerationId, Is.EqualTo(doc.GenerationId));
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }

    [Test]
    public async Task FailedTerminalSaveCanBeRetriedWithoutDiscardingCharacter()
    {
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            var storage = new DesktopStorageClient(directory, failOnReadError: true);
            var store = new RetryStore();
            var characters = new CharacterService(store, new ItemStorageService());
            var player = new Character { Name = "Campaign", IsDead = true };
            characters.SetCurrentCharacterLocal(player);
            using var network = new MultiplayerManager();
            var binding = new PhysicalSaveBinding(storage, new GameSaveService(characters),
                new SessionBinding(characters, network), characters);
            var failed = await binding.PersistDeathAsync(default);
            Assert.That(failed.Success, Is.False);
            Assert.That(characters.CurrentCharacter, Is.SameAs(player));
            store.Fail = false;
            var saved = await binding.PersistDeathAsync(default);
            Assert.That(saved.Success && saved.CharacterSaved, Is.True);
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }

    [Test]
    public async Task IncompatibleScaleIsRejectedBeforeReplacingSelectedCharacter()
    {
        var directory=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
        try
        {
            var storage=new DesktopStorageClient(directory,failOnReadError:true);
            var characters=new CharacterService(new LocalCharacterStore(storage),new ItemStorageService(new LocalItemStore(storage)));
            var savedPlayer=new Character{Name="Saved"};
            savedPlayer.SetBodyParts(new SpeciesBodyGenerator().Generate(InitialSpeciesData.Human.Definition,42));
            characters.SetCurrentCharacterLocal(savedPlayer);
            var saves=new GameSaveService(characters);
            Assert.That((await saves.SaveAllAsync(null,default)).Success,Is.True);
            var session=GameSession.CreateOnCelestialBody(savedPlayer.Id,new SessionConfig(16,42,6,RoomCount:1,MinRoomCount:0,
                MinDungeonLevels:1,MaxDungeonLevels:1){UseConnectedPhysicalStairs=true},1,1);
            session.LastControllerSnapshot=new ControllerSnapshot
            {
                Physical=new(session.World.Player.Position,PhysicalMovementContext.Space,null,0,0,0,0,0){MetresPerTile=4}
            };
            var doc=PhysicalSaveMapper.Capture(session,savedPlayer,Array.Empty<ItemInstance>(),0);
            await storage.SavePhysicalAsync(doc);
            var selected=new Character{Name="Selected"};
            characters.SetCurrentCharacterLocal(selected);
            using var network=new MultiplayerManager();
            var binding=new PhysicalSaveBinding(storage,saves,new SessionBinding(characters,network,
                calibration:new PhysicalAnatomyCalibration(GameServices.ProductionMetresPerTile)),characters);
            Assert.ThrowsAsync<InvalidOperationException>(async()=>await binding.LoadAsync(default));
            Assert.That(characters.CurrentCharacter,Is.SameAs(selected));
            Assert.That((await storage.LoadPhysicalSaveAsync())!.GenerationId,Is.EqualTo(doc.GenerationId));
        }
        finally{if(Directory.Exists(directory))Directory.Delete(directory,true);}
    }

    private sealed class RetryStore : ICharacterStore
    {
        public bool Fail { get; set; } = true;
        public Task<CharactersDocument> GetAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(new CharactersDocument());
        public Task SaveAsync(CharactersDocument document, CancellationToken cancellationToken = default)
            => Fail ? Task.FromException(new IOException("Write failed.")) : Task.CompletedTask;
    }
}
