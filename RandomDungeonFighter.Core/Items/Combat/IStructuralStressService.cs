using RandomDungeonFighter.Core.Items.Definitions;
using RandomDungeonFighter.Core.Items.Instances;
using RandomDungeonFighter.Core.Items.Validation;

namespace RandomDungeonFighter.Core.Items.Combat
{
    public interface IStructuralStressService
    {
        StressApplyResult ApplyImpact(
            ItemInstance item,
            ImpactRequest request,
            IDefinitionStore defs,
            IValidationService validation,
            ValidationContext ctx);
    }
}
