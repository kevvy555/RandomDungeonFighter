using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;

namespace RandomDungeonFighter.CoreGameEngine.Items.Combat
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
