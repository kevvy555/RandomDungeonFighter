using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;

namespace RandomDungeonFighter.CoreGameEngine.Items.Derived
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
