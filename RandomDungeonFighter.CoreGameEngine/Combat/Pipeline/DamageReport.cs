using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Combat.Injuries;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;

/// <summary>
/// Value object capturing ALL outcomes from the 9-step damage pipeline.
/// Pooled via <see cref="DamageReportPool"/> to avoid per-hit allocation.
/// Contains zero side effects — only calculation results.
/// <para>
/// Call <see cref="Reset"/> before returning to the pool to clear all state.
/// </para>
/// </summary>
public sealed class DamageReport
{
    /// <summary>The body part that was hit (from HitLocation step).</summary>
    public BodyPartComponent? HitBodyPart { get; set; }

    /// <summary>Damage remaining after armour reduction (from ArmourResolution step).</summary>
    public double DamageAfterArmour { get; set; }

    /// <summary>Wound severity resulting from the hit (from Wound step).</summary>
    public WoundSeverity WoundSeverityResult { get; set; }

    /// <summary>Tissue penetration depth (from TissueDepth step).</summary>
    public PenetrationDepth PenetrationDepthResult { get; set; }

    /// <summary>Organs struck by this hit (from OrganDamage step). Empty if no organs reached.</summary>
    public List<BodyPartComponent> OrgansHit { get; } = new();

    /// <summary>Injury effects triggered by this hit (from InjuryEffect step). Stub until Phase 8.</summary>
    public List<InjuryEffect> InjuryEffectsTriggered { get; } = new();

    /// <summary>Whether this hit caused a lethal condition (from CriticalInjury step).</summary>
    public bool IsLethal { get; set; }

    /// <summary>Death timers started by this hit (from CriticalInjury step). Stub until Phase 8.</summary>
    public List<DeathTimer> DeathTimersStarted { get; } = new();

    /// <summary>Armour parts broken by this hit (from ArmourResolution step).</summary>
    public List<ArmourBreakEntry> ArmourBreakEntries { get; } = new();

    /// <summary>
    /// Armour durability loss per coverage row (from ArmourResolution step).
    /// Applied once by <see cref="RandomDungeonFighter.CoreGameEngine.Combat.CombatOutcomeProcessor"/> — pipeline does not mutate items.
    /// </summary>
    public List<ArmourDurabilityDelta> ArmourDurabilityDeltas { get; } = new();

    /// <summary>How many armour layers skipped this hit due to partial coverage (RNG miss).</summary>
    public int ArmourPartialCoverageBypassCount { get; set; }

    /// <summary>Change in total bleed rate caused by this hit (from Bleed step).</summary>
    public double BleedRateChange { get; set; }

    /// <summary>
    /// Resets all fields to defaults. Call before returning to <see cref="DamageReportPool"/>.
    /// </summary>
    public void Reset()
    {
        HitBodyPart = null;
        DamageAfterArmour = 0.0;
        WoundSeverityResult = WoundSeverity.None;
        PenetrationDepthResult = PenetrationDepth.None;
        OrgansHit.Clear();
        InjuryEffectsTriggered.Clear();
        IsLethal = false;
        DeathTimersStarted.Clear();
        ArmourBreakEntries.Clear();
        ArmourDurabilityDeltas.Clear();
        ArmourPartialCoverageBypassCount = 0;
        BleedRateChange = 0.0;
    }
}
