using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Services;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

public sealed class GameFlowController
{
    private readonly CharacterService _characterService;
    private GameFlowState _state = new(GameFlowScreen.MainMenu);
    private EntityId? _lastDungeonCharacterId;
    private GameFlowScreen _lastDungeonReturnScreen = GameFlowScreen.MainMenu;
    private GameFlowState _craftingReturn = new(GameFlowScreen.MainMenu);

    public GameFlowController(CharacterService characterService)
    {
        _characterService = characterService;
    }

    public GameFlowState State => _state;
    public bool IsCraftingFromDungeon => _craftingReturn.Screen == GameFlowScreen.Dungeon;
    public bool HasCraftingCharacter => _characterService.CurrentCharacter is { IsDead: false };

    public event Action<GameFlowState>? StateChanged;

    private void SetState(GameFlowState state)
    {
        _state = state;
        StateChanged?.Invoke(state);
    }

    public void GoToMainMenu()
    {
        SetState(new GameFlowState(GameFlowScreen.MainMenu));
    }

    public void GoToCharacterSelection()
    {
        SetState(new GameFlowState(GameFlowScreen.CharacterSelection));
    }

    public void GoToMultiplayerLobby()
    {
        SetState(new GameFlowState(GameFlowScreen.MultiplayerLobby));
    }

    public void GoToDungeonGeneration(EntityId characterId, GameFlowScreen returnScreen)
    {
        _lastDungeonCharacterId = characterId;
        _lastDungeonReturnScreen = returnScreen;
        SetState(new GameFlowState(GameFlowScreen.DungeonGeneration, characterId, returnScreen));
    }

    /// <summary>Enter an already generated or loaded canonical session.</summary>
    public void ResumeDungeon(EntityId characterId, GameFlowScreen returnScreen = GameFlowScreen.MainMenu)
    {
        _lastDungeonCharacterId = characterId;
        _lastDungeonReturnScreen = returnScreen;
        GoToDungeon();
    }

    public void GoToDungeon()
    {
        SetState(new GameFlowState(GameFlowScreen.Dungeon, _lastDungeonCharacterId, GameFlowScreen.DungeonGeneration));
    }

    public void BackFromDungeonGeneration()
    {
        SetState(new GameFlowState(_lastDungeonReturnScreen));
    }

    public void BackFromDungeon()
    {
        if (_lastDungeonCharacterId.HasValue)
        {
            SetState(new GameFlowState(GameFlowScreen.DungeonGeneration, _lastDungeonCharacterId, _lastDungeonReturnScreen));
        }
        else
        {
            SetState(new GameFlowState(_lastDungeonReturnScreen));
        }
    }

    public void StartSinglePlayer()
    {
        var currentCharacter = _characterService.GetCurrentCharacter();
        if (currentCharacter != null)
        {
            GoToDungeonGeneration(currentCharacter.Id, GameFlowScreen.MainMenu);
        }
    }

    public void GoToCraftingHub()
    {
        _craftingReturn = _state.Screen == GameFlowScreen.Dungeon ? _state : new(GameFlowScreen.MainMenu);
        ReturnToCraftingHub();
    }

    public void GoToPartLibrary()
    {
        SetState(new GameFlowState(GameFlowScreen.PartLibrary,_craftingReturn.CharacterId,GameFlowScreen.CraftingHub));
    }

    public void BackFromCrafting()
    {
        SetState(_craftingReturn);
    }

    public void ReturnToCraftingHub()
    {
        SetState(new GameFlowState(GameFlowScreen.CraftingHub, _craftingReturn.CharacterId, _craftingReturn.Screen));
    }

    public void GoToProcessing() => SetState(new GameFlowState(GameFlowScreen.Processing, _craftingReturn.CharacterId, GameFlowScreen.CraftingHub));
    public void GoToArenaSetup() => SetState(new GameFlowState(GameFlowScreen.ArenaSetup));
    public void GoToArenaFight() => SetState(new GameFlowState(GameFlowScreen.ArenaFight, null, GameFlowScreen.ArenaSetup));
    public void GoToGameOver() => SetState(new GameFlowState(GameFlowScreen.GameOver, _state.CharacterId, GameFlowScreen.MainMenu));
    public void GoToWorldGenerationLab() => SetState(new GameFlowState(GameFlowScreen.WorldGenerationLab));

    public void GoToBodyGeneration() => SetState(new GameFlowState(GameFlowScreen.BodyGeneration));
    public void GoToControlTesting() => SetState(new GameFlowState(GameFlowScreen.ControlTesting));
    public void GoToInventory()
    {
        if (_state.Screen != GameFlowScreen.Dungeon)
            throw new InvalidOperationException("Inventory requires an active dungeon.");
        SetState(new GameFlowState(GameFlowScreen.Inventory, _state.CharacterId, GameFlowScreen.Dungeon));
    }

    public void BackFromInventory()
    {
        if (_state.Screen != GameFlowScreen.Inventory)
            throw new InvalidOperationException("Inventory is not active.");
        GoToDungeon();
    }

    public void GoToDungeonBrowser()
    {
        if (_state.Screen != GameFlowScreen.Dungeon)
            throw new InvalidOperationException("Dungeon browser requires an active dungeon.");
        SetState(new GameFlowState(GameFlowScreen.DungeonBrowser, _state.CharacterId, GameFlowScreen.Dungeon));
    }

    public void BackFromDungeonBrowser()
    {
        if (_state.Screen != GameFlowScreen.DungeonBrowser)
            throw new InvalidOperationException("Dungeon browser is not active.");
        GoToDungeon();
    }

    public void GoToBodyDamage()
    {
        if (_state.Screen != GameFlowScreen.Dungeon)
            throw new InvalidOperationException("Body inspection requires an active dungeon.");
        SetState(new GameFlowState(GameFlowScreen.BodyDamage, _state.CharacterId, GameFlowScreen.Dungeon));
    }

    public void BackFromBodyDamage()
    {
        if (_state.Screen != GameFlowScreen.BodyDamage)
            throw new InvalidOperationException("Body inspection is not active.");
        GoToDungeon();
    }

    public void GoToSaveGame()
    {
        if (_state.Screen != GameFlowScreen.Dungeon)
            throw new InvalidOperationException("Saving requires an active dungeon screen.");
        SetState(new GameFlowState(GameFlowScreen.SaveGame, _state.CharacterId, GameFlowScreen.Dungeon));
    }

    public void BackFromSaveGame()
    {
        if (_state.Screen != GameFlowScreen.SaveGame)
            throw new InvalidOperationException("The save screen is not active.");
        GoToDungeon();
    }

    public void GoToAssemblyCanvas()
    {
        SetState(new GameFlowState(GameFlowScreen.AssemblyCanvas,_craftingReturn.CharacterId,
            _state.Screen is GameFlowScreen.PartLibrary or GameFlowScreen.TemplateBrowser?_state.Screen:GameFlowScreen.CraftingHub));
    }

    public void BackFromAssembly()
    {
        if(_state.Screen!=GameFlowScreen.AssemblyCanvas)throw new InvalidOperationException("Assembly is not active.");
        if(_state.ReturnScreen==GameFlowScreen.PartLibrary)GoToPartLibrary();
        else if(_state.ReturnScreen==GameFlowScreen.TemplateBrowser)GoToTemplateBrowser();
        else ReturnToCraftingHub();
    }

    public void GoToTemplateBrowser()
    {
        SetState(new GameFlowState(GameFlowScreen.TemplateBrowser,_craftingReturn.CharacterId,GameFlowScreen.CraftingHub));
    }

    public void GoToPartAuthoring()
    {
        SetState(new GameFlowState(GameFlowScreen.PartAuthoring, _craftingReturn.CharacterId, _state.Screen==GameFlowScreen.PartLibrary?GameFlowScreen.PartLibrary:GameFlowScreen.CraftingHub));
    }

    public void BackFromPartAuthoring()
    {
        if(_state.Screen==GameFlowScreen.PartAuthoring&&_state.ReturnScreen==GameFlowScreen.PartLibrary)
            GoToPartLibrary();
        else ReturnToCraftingHub();
    }

    public void GoToForge()
    {
        SetState(new GameFlowState(GameFlowScreen.Forge, _craftingReturn.CharacterId, GameFlowScreen.CraftingHub));
    }

    public void BackFromForge()
    {
        ReturnToCraftingHub();
    }

    public void GoToSettings()
    {
        SetState(new GameFlowState(GameFlowScreen.Settings));
    }
}
