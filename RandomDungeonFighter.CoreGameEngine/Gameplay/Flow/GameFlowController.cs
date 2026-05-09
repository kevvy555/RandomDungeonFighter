using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;

using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
namespace RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;

public sealed class GameFlowController
{
    private readonly CharacterService _characterService;
    private GameFlowState _state = new(GameFlowScreen.MainMenu);
    private EntityId? _lastDungeonCharacterId;
    private GameFlowScreen _lastDungeonReturnScreen = GameFlowScreen.MainMenu;

    public GameFlowController(CharacterService characterService)
    {
        _characterService = characterService;
    }

    public GameFlowState State => _state;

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
        SetState(new GameFlowState(GameFlowScreen.CraftingHub));
    }

    public void GoToPartLibrary()
    {
        SetState(new GameFlowState(GameFlowScreen.PartLibrary));
    }

    public void BackFromCrafting()
    {
        GoToMainMenu();
    }

    public void GoToAssemblyCanvas()
    {
        SetState(new GameFlowState(GameFlowScreen.AssemblyCanvas));
    }

    public void GoToTemplateBrowser()
    {
        SetState(new GameFlowState(GameFlowScreen.TemplateBrowser));
    }

    public void GoToPartAuthoring()
    {
        SetState(new GameFlowState(GameFlowScreen.PartAuthoring));
    }

    public void BackFromPartAuthoring()
    {
        GoToCraftingHub();
    }

    public void GoToForge()
    {
        SetState(new GameFlowState(GameFlowScreen.Forge));
    }

    public void BackFromForge()
    {
        GoToCraftingHub();
    }

    public void GoToSettings()
    {
        SetState(new GameFlowState(GameFlowScreen.Settings));
    }
}
