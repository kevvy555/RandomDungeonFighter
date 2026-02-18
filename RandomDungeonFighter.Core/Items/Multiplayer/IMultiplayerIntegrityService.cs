using System.Collections.Generic;
using RandomDungeonFighter.Core.Items.Definitions;
using RandomDungeonFighter.Core.Items.Instances;
using RandomDungeonFighter.Core.Items.Validation;

namespace RandomDungeonFighter.Core.Items.Multiplayer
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
