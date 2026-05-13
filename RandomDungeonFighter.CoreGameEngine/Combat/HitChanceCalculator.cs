using System;
using RandomDungeonFighter.CoreGameEngine.Combat.Injuries;

namespace RandomDungeonFighter.CoreGameEngine.Combat;

/// <summary>
/// Pure-function hit chance calculator for creature-vs-creature combat (design W09).
/// Formula: base 70% + 2% per dexterity advantage, penalised when the weapon's
/// <see cref="Items.Derived.ItemDerivedStats.HandlingDemand"/> (from sqrt-style physical load)
/// exceeds what the wielder's effective strength can control. Penalty is curved with a floor
/// so extremely heavy weapons remain inaccurate but do not zero out all hits. Clamped to [25%, 95%].
/// </summary>
public static class HitChanceCalculator
{
    private const double BaseHitChance = 0.70;
    private const double DexModifierPerPoint = 0.02;
    private const double MinHitChance = 0.25;
    private const double MaxHitChance = 0.95;

    /// <summary>
    /// Computes the probability of a melee hit landing.
    /// </summary>
    /// <param name="attackerStrength">Raw Strength stat of the attacker.</param>
    /// <param name="attackerDexterity">Dexterity stat of the attacker.</param>
    /// <param name="defenderDexterity">Dexterity stat of the defender.</param>
    /// <param name="bloodStrengthMultiplier">
    /// Attacker's <see cref="Physical.ICreatureStats.BloodStrengthMultiplier"/>
    /// (1.0 = full blood, 0.5 = half blood volume).
    /// </param>
    /// <param name="handlingDemand">
    /// Weapon's handling demand from <see cref="Items.Derived.ItemDerivedStats.HandlingDemand"/>.
    /// Zero or negative means no weapon penalty (unarmed or trivially light weapon).
    /// </param>
    /// <param name="injuryAccuracyMultiplier">
    /// Multiplier from <see cref="StatModifierSet.AccuracyMultiplier"/> (1.0 = no injury penalty).
    /// </param>
    /// <param name="injuryStrengthMultiplier">
    /// Multiplier from <see cref="StatModifierSet.StrengthMultiplier"/> applied to effective
    /// strength for handling checks (1.0 = no injury penalty).
    /// </param>
    /// <returns>Hit probability in [0.25, 0.95].</returns>
    public static double Compute(
        double attackerStrength,
        double attackerDexterity,
        double defenderDexterity,
        double bloodStrengthMultiplier,
        double handlingDemand,
        double injuryAccuracyMultiplier = 1.0,
        double injuryStrengthMultiplier = 1.0)
    {
        // Effective strength accounts for blood loss and limb injuries (grip / control).
        var effectiveStrength = attackerStrength
            * Math.Max(0.0, bloodStrengthMultiplier)
            * Math.Max(0.0, injuryStrengthMultiplier);

        // Handling penalty: demand is derived from sqrt(mass * leverage) so SI kg stay playable.
        // Use a curved mapping so very heavy weapons are clearly worse without hard-zeroing all hits.
        var handlingPenalty = 1.0;
        if (handlingDemand > 0.0)
        {
            var handlingRatio = effectiveStrength / handlingDemand;
            var curved = Math.Pow(Math.Clamp(handlingRatio, 0.05, 12.0), 0.62);
            handlingPenalty = Math.Clamp(curved, 0.14, 1.0);
        }

        var dexAdvantage = attackerDexterity - defenderDexterity;
        var rawChance = (BaseHitChance + dexAdvantage * DexModifierPerPoint)
            * handlingPenalty
            * Math.Max(0.0, injuryAccuracyMultiplier);

        return Math.Clamp(rawChance, MinHitChance, MaxHitChance);
    }

    /// <summary>
    /// Convenience overload for when no weapon stats are available (unarmed / fallback).
    /// Uses handling penalty of 1.0 (no penalty).
    /// </summary>
    public static double ComputeUnarmed(
        double attackerDexterity,
        double defenderDexterity)
    {
        return Compute(10.0, attackerDexterity, defenderDexterity, 1.0, 0.0);
    }
}
