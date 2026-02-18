using RandomDungeonFighter.Core.Items.Definitions;

namespace RandomDungeonFighter.Core.Items.Crafting
{
    public interface IMaterialProcessingService
    {
        ProcessMaterialsResult Process(ProcessMaterialsRequest request, IDefinitionStore defs);
    }
}
