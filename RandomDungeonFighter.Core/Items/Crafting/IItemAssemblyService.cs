using RandomDungeonFighter.Core.Items.Common;
using RandomDungeonFighter.Core.Items.Definitions;
using RandomDungeonFighter.Core.Items.Instances;
using RandomDungeonFighter.Core.Items.Validation;

namespace RandomDungeonFighter.Core.Items.Crafting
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
