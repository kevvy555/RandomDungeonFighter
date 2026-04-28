using System;

namespace RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;

/// <summary>
/// Budget curve and cost calculation for monster placement (spec 2.6 / 2.7).
/// Each dungeon level receives a budget; monsters are spawned until the budget is consumed.
/// </summary>
public static class MonsterBudget
{
    /// <summary>Absolute maximum budget for any level (spec 2.6.2).</summary>
    public const int MaxBudgetCap = 100_000;

    /// <summary>
    /// Baseline budget that even depth 0 receives, sized so that several monsters
    /// can always spawn on the first level. A typical orc costs ~80-170 points
    /// (health 50-150 + damage + speed + stats), so 500 allows 3-6 orcs at level 0.
    /// </summary>
    public const int BaseBudget = 500;

    /// <summary>
    /// Additional budget added per depth level. At depth 10 this adds ~1000,
    /// meaning roughly 6-12 extra orcs become affordable.
    /// </summary>
    public const int BudgetPerLevel = 100;

    /// <summary>
    /// Computes the monster placement budget for a dungeon depth level.
    /// Formula: baseBudget + (level × BudgetPerLevel), then randomised within
    /// [base .. base × multiplier], capped at <see cref="MaxBudgetCap"/>.
    /// </summary>
    /// <param name="depthLevel">Dungeon depth level index (0 = first level).</param>
    /// <param name="rng">Shared RNG.</param>
    /// <param name="baseBudget">Override for the base budget (defaults to <see cref="BaseBudget"/>).</param>
    /// <param name="multiplier">Budget multiplier (spec says 2–3, configurable).</param>
    public static int ComputeLevelBudget(int depthLevel, Random rng, int baseBudget = BaseBudget, float multiplier = 2.5f)
    {
        // Ensure even depth 0 gets a meaningful budget that can afford multiple monsters.
        // A single orc costs ~80-170 (health alone is 50-150), so the base must be
        // in the hundreds, not single digits.
        var baseLine = baseBudget + depthLevel * BudgetPerLevel;
        var minBudget = baseLine;
        var maxBudget = (int)Math.Ceiling(baseLine * multiplier);

        var budget = rng.Next(minBudget, maxBudget + 1);
        return Math.Min(budget, MaxBudgetCap);
    }

    /// <summary>
    /// Computes the placement cost of a single monster instance (spec 2.7).
    /// Cost = Health + Speed + sum of base stats.
    /// BaseDamage is deprecated (W11) — damage comes from weapons now, but the field
    /// is still accepted for backward compatibility with existing callers.
    /// </summary>
    public static int ComputeCost(double health, double baseDamage, float speed,
        double strength, double dexterity, double intelligence)
    {
        var statSum = strength + dexterity + intelligence;
        // W11: BaseDamage removed from cost formula — weapon damage is dynamic.
        // Use strength as a proxy for combat power instead.
        var raw = health + speed + statSum + strength;
        return Math.Max(1, (int)Math.Round(raw));
    }

    /// <summary>
    /// Returns true if adding <paramref name="cost"/> to <paramref name="spent"/>
    /// stays within budget, allowing up to 10% overshoot (spec 2.7).
    /// </summary>
    public static bool CanAfford(int budget, int spent, int cost)
    {
        var maxAllowed = (int)Math.Ceiling(budget * 1.1);
        return spent + cost <= maxAllowed;
    }
}
