using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Physical.Body;

/// <summary>
/// Result of applying a wound to a body part.
/// </summary>
public sealed class WoundResult
{
    /// <summary>The body part that was wounded.</summary>
    public BodyPartComponent Part { get; init; } = null!;

    /// <summary>The type of wound that was applied by this hit.</summary>
    public WoundSeverity AppliedWoundType { get; init; }

    /// <summary>Wound severity before this hit (backward compat — computed from counts).</summary>
    public WoundSeverity PreviousSeverity { get; init; }

    /// <summary>Wound severity after this hit (backward compat — computed from counts).</summary>
    public WoundSeverity NewSeverity { get; init; }

    /// <summary>Active bleed rate after this wound (units/sec).</summary>
    public double BleedRate { get; init; }

    /// <summary>True if the wound caused a change in the computed severity level.</summary>
    public bool Escalated => NewSeverity > PreviousSeverity;
}

/// <summary>
/// Applies wound effects to body parts based on damage amount relative to part mass.
/// <para>
/// Each hit adds an independent wound of the determined type:
/// &lt; 10% of part mass → Scratch, 10–30% → Cut, &gt; 30% → DeepWound.
/// Wounds do not escalate — multiple scratches remain scratches.
/// Severing is threshold-based: a single hit must deal damage ≥ part mass × sever threshold.
/// Weapon type influences both wound classification and sever difficulty.
/// </para>
/// </summary>
public sealed class WoundService
{
    /// <summary>Damage as fraction of part mass below which it's a scratch.</summary>
    public const double ScratchThreshold = 0.10;

    /// <summary>Damage as fraction of part mass below which it's a cut (above scratch).</summary>
    public const double CutThreshold = 0.30;

    /// <summary>
    /// Base sever threshold: damage must be ≥ part mass × this value to sever in a single hit.
    /// A big orc arm (high mass) needs massive damage; a goblin finger (tiny mass) is easy.
    /// </summary>
    public const double BaseSeverThreshold = 2.00;

    /// <summary>Sever threshold multiplier for blunt weapons (harder to sever with blunt force).</summary>
    public const double BluntSeverMultiplier = 3.0;

    /// <summary>Sever threshold multiplier for piercing weapons (stabs don't sever easily).</summary>
    public const double PierceSeverMultiplier = 1.5;

    /// <summary>
    /// Applies a wound to the given body part based on the damage amount and weapon type.
    /// Each hit adds +1 to the appropriate wound count. Severing is threshold-based.
    /// Blunt wounds go to separate blunt counts (no blood loss).
    /// </summary>
    /// <param name="part">The body part being wounded.</param>
    /// <param name="damageAmount">Effective damage after armour reduction.</param>
    /// <param name="weaponType">Weapon type — affects wound classification and sever threshold.</param>
    public WoundResult ApplyWound(BodyPartComponent part, double damageAmount, WeaponType weaponType = WeaponType.Slashing)
    {
        var previous = part.CurrentWound;
        var partMass = part.Mass;

        // Already severed — no further wounding possible
        if (part.IsSevered)
        {
            return new WoundResult
            {
                Part = part,
                AppliedWoundType = WoundSeverity.None,
                PreviousSeverity = previous,
                NewSeverity = previous,
                BleedRate = part.ActiveBleedRate
            };
        }

        if (partMass <= 0.0 || damageAmount <= 0.0)
        {
            return new WoundResult
            {
                Part = part,
                AppliedWoundType = WoundSeverity.None,
                PreviousSeverity = previous,
                NewSeverity = previous,
                BleedRate = part.ActiveBleedRate
            };
        }

        var ratio = damageAmount / partMass;

        // Check for severing first — only parts that can physically be severed are eligible.
        // Organs and the Torso cannot be severed regardless of damage.
        var severThreshold = BaseSeverThreshold * SeverMultiplierFor(weaponType);
        if (part.CanBeSevered && ratio >= severThreshold)
        {
            // Severing is classified here, but IsSevered is committed by SeveranceService
            // via CombatOutcomeProcessor so cascade effects always run exactly once.
            return new WoundResult
            {
                Part = part,
                AppliedWoundType = WoundSeverity.Severed,
                PreviousSeverity = previous,
                NewSeverity = WoundSeverity.Severed,
                BleedRate = part.ActiveBleedRate
            };
        }

        // Determine wound type from damage ratio
        var woundType = ratio < ScratchThreshold ? WoundSeverity.Scratch
                      : ratio < CutThreshold     ? WoundSeverity.Cut
                      :                            WoundSeverity.DeepWound;

        // Apply the wound — blunt weapons produce non-bleeding bruise equivalents
        bool isBlunt = weaponType == WeaponType.Blunt;
        switch (woundType)
        {
            case WoundSeverity.Scratch:
                // Scratches are always cosmetic regardless of weapon type
                part.ScratchCount++;
                break;
            case WoundSeverity.Cut:
                if (isBlunt)
                    part.BluntCutCount++;
                else
                    part.CutCount++;
                break;
            case WoundSeverity.DeepWound:
                if (isBlunt)
                    part.BluntDeepWoundCount++;
                else
                    part.DeepWoundCount++;
                break;
        }

        return new WoundResult
        {
            Part = part,
            AppliedWoundType = woundType,
            PreviousSeverity = previous,
            NewSeverity = part.CurrentWound,
            BleedRate = part.ActiveBleedRate
        };
    }

    /// <summary>
    /// Returns the sever threshold multiplier for a given weapon type.
    /// Slashing weapons have the base threshold; blunt and piercing are harder.
    /// </summary>
    private static double SeverMultiplierFor(WeaponType weaponType) => weaponType switch
    {
        WeaponType.Slashing => 1.0,
        WeaponType.Blunt    => BluntSeverMultiplier,
        WeaponType.Piercing => PierceSeverMultiplier,
        _                   => 1.0
    };
}
