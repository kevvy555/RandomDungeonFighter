using System;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;

namespace RandomDungeonFighter.CoreGameEngine.Items.Combat
{
    public static class JointDamageCalculator
    {
        public static double ComputeHitDamage(
            double strikeEnergy,
            double strikeIntensity,
            double targetHardness,
            bool isHeavyStrike)
        {
            var intensity = Clamp01(strikeIntensity);
            var hardness = Math.Max(0.0, targetHardness);
            var heavyMul = isHeavyStrike ? 1.35 : 1.0;
            return Math.Max(0.0, strikeEnergy * intensity * hardness * heavyMul);
        }

        public static double ComputeStrikeEnergy(
            ItemDerivedStats derived,
            EntityId contactPartId,
            double wielderStrength,
            WeaponImpactMode mode,
            CombatTuning tuning)
        {
            var baseEnergy = derived.DamagePotential;
            if (derived.DamagePotentialByPart is not null
                && derived.DamagePotentialByPart.TryGetValue(contactPartId, out var profile))
            {
                baseEnergy = profile.Damage;
            }

            if (mode == WeaponImpactMode.Mining)
            {
                var strengthMul = Math.Max(0.0, wielderStrength / 50.0);
                return baseEnergy * strengthMul * tuning.MiningJointDamageScale;
            }

            return baseEnergy * tuning.CombatJointDamageScale;
        }

        private static double Clamp01(double v) => v < 0 ? 0 : (v > 1 ? 1 : v);
    }
}
