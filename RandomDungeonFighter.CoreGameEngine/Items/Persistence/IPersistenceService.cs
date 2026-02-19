using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;

namespace RandomDungeonFighter.CoreGameEngine.Items.Persistence
{
    public interface IPersistenceService
    {
        CharacterInstance LoadCharacter(string filePath, IDefinitionStore defs);
        void SaveCharacter(string filePath, CharacterInstance character);

        ItemInstance LoadItem(string filePath, IDefinitionStore defs);
        void SaveItem(string filePath, ItemInstance item);

        SessionState LoadSession(string filePath, IDefinitionStore defs);
        void SaveSession(string filePath, SessionState session);
    }
}
