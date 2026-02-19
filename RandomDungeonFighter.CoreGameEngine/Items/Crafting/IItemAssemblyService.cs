using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;

namespace RandomDungeonFighter.CoreGameEngine.Items.Crafting
{
    public interface IItemAssemblyService
    {
        CreateEmptyItemResult CreateEmptyItem(PartInstance rootPart, SchemaVersion schema, DefinitionVersion defsVersion);

        AssemblyResult Attach(
            ItemInstance item,
            AttachPartRequest request,
            IDefinitionStore defs,
            IValidationService validation,
            ValidationContext ctx);

        DetachResult Detach(
            ItemInstance item,
            EntityId partId,
            IDefinitionStore defs,
            IValidationService validation,
            ValidationContext ctx);

        AssemblyResult Finalize(
            ItemInstance item,
            IDefinitionStore defs,
            IValidationService validation,
            ValidationContext ctx);
    }
}
