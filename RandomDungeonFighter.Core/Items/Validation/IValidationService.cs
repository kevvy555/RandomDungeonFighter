using RandomDungeonFighter.Core.Items.Common;
using RandomDungeonFighter.Core.Items.Crafting;
using RandomDungeonFighter.Core.Items.Definitions;
using RandomDungeonFighter.Core.Items.Instances;

namespace RandomDungeonFighter.Core.Items.Validation
{
    public interface IValidationService
    {
        ValidationResult ValidateItemGraph(ItemInstance item, ValidationContext ctx);
        ValidationResult ValidateCharacter(CharacterInstance character, ValidationContext ctx);
        ValidationResult ValidateCraftRequest(ICraftRequest request, ValidationContext ctx);
    }
}
