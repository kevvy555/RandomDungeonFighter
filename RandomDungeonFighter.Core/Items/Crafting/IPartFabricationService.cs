using RandomDungeonFighter.Core.Items.Definitions;

namespace RandomDungeonFighter.Core.Items.Crafting
{
    public interface IPartFabricationService
    {
        CraftPartResult Craft(CraftPartRequest request, IDefinitionStore defs);
    }
}
