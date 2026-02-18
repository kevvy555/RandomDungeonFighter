using RandomDungeonFighter.Core.Items.Definitions;
using RandomDungeonFighter.Core.Items.Validation;

namespace RandomDungeonFighter.Core.Items.Simulation
{
    public interface ICombatResolutionService
    {
        AttackResult ResolveAttack(AttackContext ctx, IDefinitionStore defs, IValidationService validation);
    }
}
