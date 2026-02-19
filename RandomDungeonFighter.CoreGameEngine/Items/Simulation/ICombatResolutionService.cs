using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;

namespace RandomDungeonFighter.CoreGameEngine.Items.Simulation
{
    public interface ICombatResolutionService
    {
        AttackResult ResolveAttack(AttackContext ctx, IDefinitionStore defs, IValidationService validation);
    }
}
