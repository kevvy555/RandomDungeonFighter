using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Physical.Body;

/// <summary>
/// Result of applying a wound to a body part.
/// </summary>
public sealed class WoundResult
{
    /// <summary>The body part that was wounded.</summary>
    public BodyPartComponent Part { get; init; } = null!;

    /// <summary>Wound severity before this hit.</summary>
    public WoundSeverity PreviousSeverity { get; init; }

    /// <summary>Wound severity after this hit.</summary>
    public WoundSeverity NewSeverity { get; init; }

    /// <summary>Active bleed rate after this wound (units/sec).</summary>
    public double BleedRate { get; init; }

    /// <summary>True if the wound escalated severity.</summary>
    public bool Escalated => NewSeverity > PreviousSeverity;
}

/// <summary>
/// Applies wound effects to body parts based on damage amount relative to part mass.
/// <para>
/// Severity thresholds (fraction of part mass):
/// &lt; 10% → Scratch, 10–30% → Cut, &gt; 30% → DeepWound, &gt; 200% → Severed.
/// A hit on an already-wounded part escalates severity by one level.
/// Two consecutive DeepWound-level hits on the same part will sever it.
/// </para>
/// </summary>
public sealed class WoundService
{
    /// <summary>Damage as fraction of part mass below which it's a scratch.</summary>
    public const double ScratchThreshold = 0.10;

    /// <summary>Damage as fraction of part mass below which it's a cut (above scratch).</summary>
    public const double CutThreshold = 0.30;

    /// <summary>Damage as fraction of part mass at or above which the limb is severed outright.</summary>
    public const double SeveredThreshold = 2.00;

    /// <summary>
    /// Applies a wound to the given body part based on the damage amount.
    /// Severity is determined by damage as a fraction of the part's mass.
    /// Existing wounds escalate: a Cut on a Scratched part becomes a Cut;
    /// a Scratch on a Cut part becomes a DeepWound.
    /// A massive single hit (≥ 200% of part mass) severs the limb outright.
    /// Two consecutive DeepWound-level hits on the same part also sever it.
    /// </summary>
    public WoundResult ApplyWound(BodyPartComponent part, double damageAmount)
    {
        var previous = part.CurrentWound;
        var partMass = part.Mass;

        // Already severed — no further wound escalation possible
        if (previous == WoundSeverity.Severed)
        {
            return new WoundResult
            {
                Part = part,
                PreviousSeverity = previous,
                NewSeverity = previous,
                BleedRate = part.ActiveBleedRate
            };
        }

        // Determine base severity from damage ratio
        WoundSeverity baseSeverity;
        if (partMass <= 0.0 || damageAmount <= 0.0)
        {
            baseSeverity = WoundSeverity.None;
        }
        else
        {
            var ratio = damageAmount / partMass;

            // Massive single hit severs outright
            if (ratio >= SeveredThreshold)
            {
                part.CurrentWound = WoundSeverity.Severed;
                return new WoundResult
                {
                    Part = part,
                    PreviousSeverity = previous,
                    NewSeverity = WoundSeverity.Severed,
                    BleedRate = part.ActiveBleedRate
                };
            }

            baseSeverity = ratio < ScratchThreshold ? WoundSeverity.Scratch
                         : ratio < CutThreshold     ? WoundSeverity.Cut
                         :                            WoundSeverity.DeepWound;
        }

        // Escalate: take the higher of the new hit severity or one level above the existing wound
        WoundSeverity escalated;
        if (baseSeverity == WoundSeverity.None)
        {
            escalated = previous;
        }
        else if (previous >= WoundSeverity.DeepWound && baseSeverity >= WoundSeverity.DeepWound)
        {
            // Two strong hits on the same part sever it
            escalated = WoundSeverity.Severed;
        }
        else if (previous < baseSeverity)
        {
            escalated = baseSeverity;
        }
        else if (previous < WoundSeverity.DeepWound)
        {
            escalated = previous + 1;
        }
        else
        {
            escalated = WoundSeverity.DeepWound;
        }

        part.CurrentWound = escalated;

        return new WoundResult
        {
            Part = part,
            PreviousSeverity = previous,
            NewSeverity = escalated,
            BleedRate = part.ActiveBleedRate
        };
    }
}
