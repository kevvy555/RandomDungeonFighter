using System;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;

namespace RandomDungeonFighter.CoreGameEngine.Items.Magic
{
    /// <summary>
    /// Deterministic lifeforce resource operations.
    /// </summary>
    public sealed class LifeforceService : ILifeforceService
    {
        public LifeforceDrainResult Drain(CharacterInstance character, double amount)
        {
            amount = Math.Max(0.0, amount);

            var before = character.LifeforceCurrent;
            var drained = Math.Min(before, amount);
            var after = before - drained;

            character.LifeforceCurrent = after;

            return new LifeforceDrainResult(
                Drained: drained,
                Remaining: after,
                Depleted: after <= 0.0);
        }

        public LifeforceRegenResult Regenerate(CharacterInstance character, double deltaSeconds)
        {
            deltaSeconds = Math.Max(0.0, deltaSeconds);

            var before = character.LifeforceCurrent;
            var regen = Math.Max(0.0, character.LifeforceRegenPerSecond) * deltaSeconds;

            var after = Math.Min(character.LifeforceMax, before + regen);
            character.LifeforceCurrent = after;

            return new LifeforceRegenResult(
                Regenerated: after - before,
                Current: after);
        }
    }
}
