using RandomDungeonFighter.CoreGameEngine.Items.Definitions;

namespace RandomDungeonFighter.CoreGameEngine.Items.Crafting
{
    public interface IPartFabricationService
    {
        CraftPartResult Craft(CraftPartRequest request, IDefinitionStore defs);
    }
}
