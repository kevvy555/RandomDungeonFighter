using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;

namespace RandomDungeonFighter.CoreGameEngine.Items.Derived
{
    public interface IDerivedStatsService
    {
        ItemDerivedStats ComputeItem(ItemInstance item, ICreatureStats? wielder, IDefinitionStore defs);

        EncumbranceDerived ComputeEncumbrance(
            ICreatureStats character,
            IEnumerable<ItemInstance> resolvedItems,
            IDefinitionStore defs);
    }
}
