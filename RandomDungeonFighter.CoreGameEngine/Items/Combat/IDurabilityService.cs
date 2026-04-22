using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;

namespace RandomDungeonFighter.CoreGameEngine.Items.Combat
{
    public interface IDurabilityService
    {
        DurabilityWearResult ApplyWear(
            ItemInstance item,
            DurabilityWearRequest request,
            IDefinitionStore defs);

        /// <summary>
        /// Computes the durability effectiveness factor for a given durability value.
        /// Returns 1.0 at full durability, scaling down as durability drops.
        /// </summary>
        static double EffectivenessFactor(double durability01)
        {
            if (durability01 >= 0.8) return 1.0;
            if (durability01 >= 0.5) return 0.85 + (durability01 - 0.5) * 0.5;
            if (durability01 >= 0.2) return 0.60 + (durability01 - 0.2) * 0.8333;
            if (durability01 >= 0.05) return 0.20 + (durability01 - 0.05) * 2.6667;
            return durability01 * 4.0;
        }

        /// <summary>
        /// Returns a human-readable condition label for a 0..1 durability value.
        /// </summary>
        static string ConditionLabel(double durability01)
        {
            if (durability01 >= 0.8) return "Pristine";
            if (durability01 >= 0.5) return "Worn";
            if (durability01 >= 0.2) return "Damaged";
            if (durability01 >= 0.05) return "Critical";
            return "Broken";
        }
    }
}
