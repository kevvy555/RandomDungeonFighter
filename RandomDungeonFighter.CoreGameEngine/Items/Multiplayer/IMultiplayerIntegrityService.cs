using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;
using RandomDungeonFighter.CoreGameEngine.Physical;

namespace RandomDungeonFighter.CoreGameEngine.Items.Multiplayer
{
    public interface IMultiplayerIntegrityService
    {
        ValidationResult ValidateReceivedItem(ItemInstance item, ValidationContext ctx, IValidationService validation);
        ValidationResult ValidateReceivedCharacter(ICreatureStats character, ValidationContext ctx, IValidationService validation);

        /// <summary>
        /// Deterministic hash for desync detection (requires stable ordering).
        /// </summary>
        string ComputeStateHash(ItemInstance item, IDefinitionStore defs);

        string ComputeStateHash(ICreatureStats character, IEnumerable<ItemInstance> resolvedItems, IDefinitionStore defs);
    }
}
