using System.Collections.Generic;
using RandomDungeonFighter.Core.Items.Definitions;
using RandomDungeonFighter.Core.Items.Instances;

namespace RandomDungeonFighter.Core.Items.Derived
{
    public interface IDerivedStatsService
    {
        ItemDerivedStats ComputeItem(ItemInstance item, CharacterInstance? wielder, IDefinitionStore defs);

        EncumbranceDerived ComputeEncumbrance(
            CharacterInstance character,
            IEnumerable<ItemInstance> resolvedItems,
            IDefinitionStore defs);
    }
}
