using System.Collections.Generic;
using RandomDungeonFighter.Core.Items.Common;
using RandomDungeonFighter.Core.Items.Definitions;
using RandomDungeonFighter.Core.Items.Instances;

namespace RandomDungeonFighter.Core.Items.Combat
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
