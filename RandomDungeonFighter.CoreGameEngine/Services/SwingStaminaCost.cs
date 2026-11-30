using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;

namespace RandomDungeonFighter.CoreGameEngine.Services;

/// <summary>Same handling, complexity and encumbrance calculation for mining and melee.</summary>
public static class SwingStaminaCost
{
    public static double Compute(ICreatureStats wielder,ItemDerivedStats stats,IDerivedStatsService derived,
        IDefinitionStore definitions,CombatTuning tuning)
    {
        var ratio=wielder.Strength/Math.Max(1e-9,stats.HandlingDemand);
        var complexity=1+stats.ComplexityScore*tuning.ComplexityMultiplierScale;
        var handling=1/Math.Max(tuning.MinHandlingPenaltyCap,ratio);
        var encumbrance=derived.ComputeEncumbrance(wielder,Array.Empty<ItemInstance>(),definitions);
        return Math.Max(tuning.MinStaminaCostPerSwing,tuning.BaseStaminaCostPerSwing*complexity*handling*
            (1+encumbrance.EncumbranceRatio*tuning.EncumbranceCostScale));
    }
}
