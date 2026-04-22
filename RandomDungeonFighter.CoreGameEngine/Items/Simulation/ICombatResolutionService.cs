using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;

namespace RandomDungeonFighter.CoreGameEngine.Items.Simulation
{
    public interface ICombatResolutionService
    {
        /// <summary>
        /// Resolves a character-vs-character attack (original pathway).
        /// </summary>
        AttackResult ResolveAttack(AttackContext ctx, IDefinitionStore defs, IValidationService validation);

        /// <summary>
        /// Resolves an attack against any <see cref="Combat.IDamageable"/> target
        /// (tile, character, dropped item, etc.).
        /// </summary>
        UniversalAttackResult ResolveUniversalAttack(UniversalAttackContext ctx, IDefinitionStore defs);
    }
}
