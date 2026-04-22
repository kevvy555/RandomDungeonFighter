using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;

namespace RandomDungeonFighter.CoreGameEngine.Items.Combat
{
    public interface IImpactResolver
    {
        /// <summary>
        /// Deterministically selects an active contact part given an external roll.
        /// RNG is not created here; caller provides ContactSelectionRoll.
        /// </summary>
        EntityId SelectActiveContactPart(ItemInstance item, IDefinitionStore defs, int roll);

        /// <summary>
        /// Returns candidate parts in deterministic order (used for UI/debug).
        /// </summary>
        IReadOnlyList<EntityId> GetContactCandidates(ItemInstance item, IDefinitionStore defs);
    }
}
