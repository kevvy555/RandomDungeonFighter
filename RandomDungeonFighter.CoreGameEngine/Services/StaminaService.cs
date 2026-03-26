using System;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;

namespace RandomDungeonFighter.CoreGameEngine.Services
{
    /// <summary>
    /// Deterministic stamina resource operations, parallel to <see cref="Items.Magic.LifeforceService"/>.
    /// </summary>
    public sealed class StaminaService : IStaminaService
    {
        public StaminaDrainResult Drain(CharacterInstance character, double amount)
        {
            amount = Math.Max(0.0, amount);

            var before = character.StaminaCurrent;
            var drained = Math.Min(before, amount);
            var after = before - drained;

            character.StaminaCurrent = after;

            return new StaminaDrainResult(
                Drained: drained,
                Remaining: after,
                Exhausted: after <= 0.0);
        }

        public StaminaRegenResult Regenerate(CharacterInstance character, double deltaSeconds)
        {
            deltaSeconds = Math.Max(0.0, deltaSeconds);

            var before = character.StaminaCurrent;
            var regen = Math.Max(0.0, character.StaminaRegenPerSecond) * deltaSeconds;

            var after = Math.Min(character.StaminaMax, before + regen);
            character.StaminaCurrent = after;

            return new StaminaRegenResult(
                Regenerated: after - before,
                Current: after);
        }

        public bool CanAfford(CharacterInstance character, double amount)
        {
            return character.StaminaCurrent >= Math.Max(0.0, amount);
        }
    }
}
