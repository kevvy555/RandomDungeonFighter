using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
namespace RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;

public enum GameFlowScreen
{
    MainMenu,
    CharacterSelection,
    MultiplayerLobby,
    DungeonGeneration,
    Dungeon,
    CraftingHub,
    PartLibrary,
    AssemblyCanvas,
    TemplateBrowser,
    PartAuthoring,
    Forge,
    Settings
}
