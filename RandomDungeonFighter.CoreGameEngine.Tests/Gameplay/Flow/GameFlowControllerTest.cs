using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Tests.Support;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Gameplay.Flow;

[TestFixture]
public sealed class GameFlowControllerTest
{
    private CharacterService _characterService = null!;
    private GameFlowController _flow = null!;

    [SetUp]
    public void SetUp()
    {
        _characterService = new CharacterService(new InMemoryCharacterStore(), new ItemStorageService());
        _flow = new GameFlowController(_characterService);
    }

    [Test]
    public void Initial_state_is_main_menu()
    {
        Assert.That(_flow.State.Screen, Is.EqualTo(GameFlowScreen.MainMenu));
    }

    [Test]
    public void GoToCharacterSelection_updates_screen()
    {
        _flow.GoToCharacterSelection();
        Assert.That(_flow.State.Screen, Is.EqualTo(GameFlowScreen.CharacterSelection));
    }

    [Test]
    public void Dungeon_flow_round_trip_preserves_character_and_return_screen()
    {
        var characterId = EntityId.New();
        _flow.GoToDungeonGeneration(characterId, GameFlowScreen.CharacterSelection);
        Assert.That(_flow.State.Screen, Is.EqualTo(GameFlowScreen.DungeonGeneration));
        Assert.That(_flow.State.CharacterId, Is.EqualTo(characterId));
        Assert.That(_flow.State.ReturnScreen, Is.EqualTo(GameFlowScreen.CharacterSelection));

        _flow.GoToDungeon();
        Assert.That(_flow.State.Screen, Is.EqualTo(GameFlowScreen.Dungeon));

        _flow.BackFromDungeon();
        Assert.That(_flow.State.Screen, Is.EqualTo(GameFlowScreen.DungeonGeneration));
        Assert.That(_flow.State.CharacterId, Is.EqualTo(characterId));

        _flow.BackFromDungeonGeneration();
        Assert.That(_flow.State.Screen, Is.EqualTo(GameFlowScreen.CharacterSelection));
    }

    [Test]
    public void StartSinglePlayer_with_current_character_navigates_to_dungeon_generation()
    {
        var character = new Character { Id = EntityId.New(), Name = "Test Hero", Kind = CharacterKind.Player };
        _characterService.SetCurrentCharacter(character);

        _flow.StartSinglePlayer();

        Assert.Multiple(() =>
        {
            Assert.That(_flow.State.Screen, Is.EqualTo(GameFlowScreen.DungeonGeneration));
            Assert.That(_flow.State.CharacterId, Is.EqualTo(character.Id));
            Assert.That(_flow.State.ReturnScreen, Is.EqualTo(GameFlowScreen.MainMenu));
        });
    }

    [Test]
    public void Crafting_navigation_returns_to_hub_then_main_menu()
    {
        _flow.GoToCraftingHub();
        Assert.That(_flow.State.Screen, Is.EqualTo(GameFlowScreen.CraftingHub));

        _flow.GoToAssemblyCanvas();
        Assert.That(_flow.State.Screen, Is.EqualTo(GameFlowScreen.AssemblyCanvas));

        _flow.BackFromCrafting();
        Assert.That(_flow.State.Screen, Is.EqualTo(GameFlowScreen.MainMenu));
    }

    [Test]
    public void StateChanged_fires_when_screen_changes()
    {
        GameFlowState? captured = null;
        _flow.StateChanged += state => captured = state;

        _flow.GoToSettings();

        Assert.That(captured, Is.Not.Null);
        Assert.That(captured!.Screen, Is.EqualTo(GameFlowScreen.Settings));
    }
}
