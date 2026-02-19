using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;

namespace RandomDungeonFighter.CoreGameEngine.Items.Validation
{
    public interface IValidationService
    {
        ValidationResult ValidateItemGraph(ItemInstance item, ValidationContext ctx);
        ValidationResult ValidateCharacter(CharacterInstance character, ValidationContext ctx);
        ValidationResult ValidateCraftRequest(ICraftRequest request, ValidationContext ctx);
    }
}
