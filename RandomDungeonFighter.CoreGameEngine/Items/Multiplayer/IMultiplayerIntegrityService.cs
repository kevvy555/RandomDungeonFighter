using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;

namespace RandomDungeonFighter.CoreGameEngine.Items.Multiplayer
{
    public interface IMultiplayerIntegrityService
    {
        ValidationResult ValidateReceivedItem(ItemInstance item, ValidationContext ctx, IValidationService validation);
        ValidationResult ValidateReceivedCharacter(CharacterInstance character, ValidationContext ctx, IValidationService validation);

        /// <summary>
        /// Deterministic hash for desync detection (requires stable ordering).
        /// </summary>
        string ComputeStateHash(ItemInstance item, IDefinitionStore defs);

        string ComputeStateHash(CharacterInstance character, IEnumerable<ItemInstance> resolvedItems, IDefinitionStore defs);
    }
}
