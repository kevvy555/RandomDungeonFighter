using RandomDungeonFighter.Core.Items.Definitions;
using RandomDungeonFighter.Core.Items.Instances;

namespace RandomDungeonFighter.Core.Items.Persistence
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
