using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Storage;

namespace RandomDungeonFighter.Godot.Tests.Gameplay;

public sealed class GameFlowControllerTest
{
    private static GameFlowController CreateFlow()
        => new(new CharacterService(new EmptyStore(), new ItemStorageService()));

    [Test]
    public void CraftingSubscreensReturnToOriginalDungeon()
    {
        var flow = CreateFlow();
        var character = EntityId.New();
        flow.ResumeDungeon(character);
        flow.GoToCraftingHub();
        flow.GoToPartAuthoring();
        flow.BackFromPartAuthoring();
        Assert.That(flow.State.Screen, Is.EqualTo(GameFlowScreen.CraftingHub));
        flow.GoToForge();
        Assert.That(flow.State.Screen, Is.EqualTo(GameFlowScreen.Forge));
        Assert.That(flow.State.CharacterId, Is.EqualTo(character));
        Assert.That(flow.State.ReturnScreen, Is.EqualTo(GameFlowScreen.CraftingHub));
        flow.BackFromForge();
        Assert.That(flow.State.Screen, Is.EqualTo(GameFlowScreen.CraftingHub));
        flow.GoToProcessing();
        flow.ReturnToCraftingHub();
        flow.BackFromCrafting();
        Assert.That(flow.State.Screen, Is.EqualTo(GameFlowScreen.Dungeon));
        Assert.That(flow.State.CharacterId, Is.EqualTo(character));
    }

    [Test]
    public void CraftingOpenedFromMenuReturnsToMenu()
    {
        var flow = CreateFlow();
        flow.GoToCraftingHub();
        flow.GoToForge();
        flow.BackFromForge();
        flow.BackFromCrafting();
        Assert.That(flow.State.Screen, Is.EqualTo(GameFlowScreen.MainMenu));
    }

    [Test]
    public void SaveAndResumeRetainsCharacterAndGenerationReturn()
    {
        var flow = CreateFlow();
        var character = EntityId.New();
        flow.ResumeDungeon(character, GameFlowScreen.MultiplayerLobby);
        flow.GoToSaveGame();
        Assert.That(flow.State.Screen, Is.EqualTo(GameFlowScreen.SaveGame));
        flow.BackFromSaveGame();
        Assert.That(flow.State.CharacterId, Is.EqualTo(character));
        flow.BackFromDungeon();
        flow.BackFromDungeonGeneration();
        Assert.That(flow.State.Screen, Is.EqualTo(GameFlowScreen.MultiplayerLobby));
    }

    [Test]
    public void ArenaAndDebugRoutesAreCanonical()
    {
        var flow = CreateFlow();
        flow.GoToArenaSetup();
        flow.GoToArenaFight();
        Assert.That(flow.State.ReturnScreen, Is.EqualTo(GameFlowScreen.ArenaSetup));
        flow.GoToGameOver();
        Assert.That(flow.State.Screen, Is.EqualTo(GameFlowScreen.GameOver));
        flow.GoToControlTesting();
        Assert.That(flow.State.Screen, Is.EqualTo(GameFlowScreen.ControlTesting));
        Assert.Throws<InvalidOperationException>(() => flow.GoToSaveGame());
    }

    [Test]
    public void AnatomyReturnsToSameDungeonCharacterAndRejectsMenuAccess()
    {
        var flow = CreateFlow();
        Assert.Throws<InvalidOperationException>(() => flow.GoToBodyDamage());
        var id = EntityId.New();
        flow.ResumeDungeon(id);
        flow.GoToBodyDamage();
        Assert.That(flow.State.Screen, Is.EqualTo(GameFlowScreen.BodyDamage));
        Assert.That(flow.State.CharacterId, Is.EqualTo(id));
        flow.BackFromBodyDamage();
        Assert.That(flow.State.Screen, Is.EqualTo(GameFlowScreen.Dungeon));
        Assert.That(flow.State.CharacterId, Is.EqualTo(id));
    }

    [Test]
    public void InventoryReturnsToSameDungeon()
    {
        var flow = CreateFlow();
        Assert.Throws<InvalidOperationException>(() => flow.GoToInventory());
        var id = EntityId.New();
        flow.ResumeDungeon(id);
        flow.GoToInventory();
        Assert.That(flow.State.Screen, Is.EqualTo(GameFlowScreen.Inventory));
        flow.BackFromInventory();
        Assert.That(flow.State.CharacterId, Is.EqualTo(id));
        Assert.That(flow.State.Screen, Is.EqualTo(GameFlowScreen.Dungeon));
    }

    [Test]
    public void MainMenuDestinationsReturnToMainMenu()
    {
        var flow = CreateFlow();
        foreach (var (open, expected) in new (Action, GameFlowScreen)[]
        {
            (flow.GoToCharacterSelection, GameFlowScreen.CharacterSelection),
            (flow.GoToMultiplayerLobby, GameFlowScreen.MultiplayerLobby),
            (flow.GoToSettings, GameFlowScreen.Settings),
            (flow.GoToControlTesting, GameFlowScreen.ControlTesting),
            (flow.GoToArenaSetup, GameFlowScreen.ArenaSetup)
        })
        {
            open();
            Assert.That(flow.State.Screen, Is.EqualTo(expected));
            flow.GoToMainMenu();
            Assert.That(flow.State.Screen, Is.EqualTo(GameFlowScreen.MainMenu));
        }
    }

    [Test]
    public void SinglePlayerUsesCurrentIdentityAndReturnsToMenu()
    {
        var service = new CharacterService(new EmptyStore(), new ItemStorageService());
        var flow = new GameFlowController(service);
        flow.StartSinglePlayer();
        Assert.That(flow.State.Screen, Is.EqualTo(GameFlowScreen.MainMenu));
        var character = new Character { Id = EntityId.New(), Name = "Selected" };
        service.SetCurrentCharacterLocal(character);
        flow.StartSinglePlayer();
        Assert.That(flow.State.Screen, Is.EqualTo(GameFlowScreen.DungeonGeneration));
        Assert.That(flow.State.CharacterId, Is.EqualTo(character.Id));
        flow.BackFromDungeonGeneration();
        Assert.That(flow.State.Screen, Is.EqualTo(GameFlowScreen.MainMenu));
    }

    private sealed class EmptyStore : ICharacterStore
    {
        public Task<CharactersDocument> GetAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(new CharactersDocument());
        public Task SaveAsync(CharactersDocument doc, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }
}
