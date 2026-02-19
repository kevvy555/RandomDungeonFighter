using RandomDungeonFighter.CoreGameEngine.Items.Definitions;

namespace RandomDungeonFighter.CoreGameEngine.Items.Crafting
{
    public interface IMaterialProcessingService
    {
        ProcessMaterialsResult Process(ProcessMaterialsRequest request, IDefinitionStore defs);
    }
}
