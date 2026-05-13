using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Combat.Injuries;
using RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;
using RandomDungeonFighter.CoreGameEngine.Items.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Combat;

/// <summary>
/// Immutable snapshot of which body part was struck. Safe to retain after the pooled
/// <see cref="DamageReport"/> is recycled.
/// </summary>
public sealed class HitBodyPartSnapshot
{
    public BodyPartType PartType { get; init; }
    public string? OrganType { get; init; }
    public EntityId ComponentId { get; init; }
}

/// <summary>
/// Immutable snapshot of an organ reached by the hit.
/// </summary>
public sealed class OrganHitSnapshot
{
    public BodyPartType PartType { get; init; }
    public string? OrganType { get; init; }
    public EntityId ComponentId { get; init; }
}

/// <summary>
/// Copy of <see cref="ArmourBreakEntry"/> data independent of the pooled report's list.
/// </summary>
public sealed class ArmourBreakSnapshot
{
    public EntityId BrokenPartId { get; init; }
    public EntityId ArmourItemId { get; init; }
    public DefinitionId MaterialId { get; init; }
    public List<EntityId> ExposedBodyParts { get; init; } = new();
}

/// <summary>
/// Copy of <see cref="InjuryEffect"/> for outward consumers.
/// </summary>
public sealed class InjuryEffectSnapshot : IInjurySpecialEffectView
{
    public string AffectedStat { get; init; } = string.Empty;
    public double Multiplier { get; init; }
    public string? SpecialEffect { get; init; }
    public BodyPartType SourcePartType { get; init; }
    public WoundSeverity TriggeringSeverity { get; init; }
}

/// <summary>
/// Copy of <see cref="DeathTimer"/> for outward consumers.
/// </summary>
public sealed class DeathTimerSnapshot
{
    public string OrganType { get; init; } = string.Empty;
    public string Cause { get; init; } = string.Empty;
    public double RemainingGameSeconds { get; init; }
    public bool IsPaused { get; init; }
}

/// <summary>
/// Authoritative, safe-to-retain result of a single combat resolution. Built from the
/// pooled <see cref="DamageReport"/> before it is returned to the pool.
/// </summary>
public sealed class CombatHitOutcome
{
    /// <summary>True when the pipeline selected a hit body part.</summary>
    public bool StrikeLanded { get; init; }

    /// <summary>Raw damage from the attack packet (pre target-side pipeline tuning).</summary>
    public double RawDamage { get; init; }

    public double StrikeIntensity { get; init; }
    public double WeaponSurfaceHardness { get; init; }
    public WeaponType WeaponType { get; init; }

    public double DamageAfterArmour { get; init; }

    /// <summary>
    /// Use for float text, splatter, and other feedback: post-armour damage on a real hit, else 0.
    /// </summary>
    public double DamageForFeedback { get; init; }

    public WoundSeverity WoundSeverityResult { get; init; }
    public PenetrationDepth PenetrationDepthResult { get; init; }
    public double BleedRateChange { get; init; }
    public bool IsLethal { get; init; }

    public HitBodyPartSnapshot? HitBodyPart { get; init; }

    public IReadOnlyList<OrganHitSnapshot> OrgansHit { get; init; } =
        Array.Empty<OrganHitSnapshot>();

    public IReadOnlyList<InjuryEffectSnapshot> InjuryEffectsTriggered { get; init; } =
        Array.Empty<InjuryEffectSnapshot>();

    public IReadOnlyList<ArmourBreakSnapshot> ArmourBreakEntries { get; init; } =
        Array.Empty<ArmourBreakSnapshot>();

    /// <summary>Armour layers that did not intercept due to partial coverage RNG.</summary>
    public int ArmourPartialCoverageBypassCount { get; init; }

    public IReadOnlyList<DeathTimerSnapshot> DeathTimersStarted { get; init; } =
        Array.Empty<DeathTimerSnapshot>();

    public SeveranceReport? Severance { get; init; }

    /// <summary>True when attacker weapon durability wear ran after this hit.</summary>
    public bool AttackerWeaponWearApplied { get; init; }

    /// <summary>
    /// True when wear left the weapon's root part at zero durability (weapon unusable for further melee).
    /// </summary>
    public bool AttackerWeaponRootSpentAfterWear { get; init; }

    /// <summary>
    /// Captures all fields from <paramref name="report"/> into new lists and value objects
    /// so the outcome stays valid after <see cref="DamageReport.Reset"/> / pool return.
    /// </summary>
    public static CombatHitOutcome From(
        DamageReport report,
        DamagePacket packet,
        SeveranceReport? severance,
        DurabilityWearResult? attackerWeaponWear = null)
    {
        var strikeLanded = report.HitBodyPart is not null;
        var damageAfter = report.DamageAfterArmour;

        HitBodyPartSnapshot? hit = null;
        if (report.HitBodyPart is { } p)
        {
            hit = new HitBodyPartSnapshot
            {
                PartType = p.PartType,
                OrganType = p.OrganType,
                ComponentId = p.ComponentId
            };
        }

        var organs = new List<OrganHitSnapshot>(report.OrgansHit.Count);
        foreach (var o in report.OrgansHit)
        {
            organs.Add(new OrganHitSnapshot
            {
                PartType = o.PartType,
                OrganType = o.OrganType,
                ComponentId = o.ComponentId
            });
        }

        var effects = new List<InjuryEffectSnapshot>(report.InjuryEffectsTriggered.Count);
        foreach (var e in report.InjuryEffectsTriggered)
        {
            effects.Add(new InjuryEffectSnapshot
            {
                AffectedStat = e.AffectedStat,
                Multiplier = e.Multiplier,
                SpecialEffect = e.SpecialEffect,
                SourcePartType = e.SourcePartType,
                TriggeringSeverity = e.TriggeringSeverity
            });
        }

        var breaks = new List<ArmourBreakSnapshot>(report.ArmourBreakEntries.Count);
        foreach (var b in report.ArmourBreakEntries)
        {
            var exposed = new List<EntityId>(b.ExposedBodyParts);
            breaks.Add(new ArmourBreakSnapshot
            {
                BrokenPartId = b.BrokenPartId,
                ArmourItemId = b.ArmourItemId,
                MaterialId = b.MaterialId,
                ExposedBodyParts = exposed
            });
        }

        var timers = new List<DeathTimerSnapshot>(report.DeathTimersStarted.Count);
        foreach (var t in report.DeathTimersStarted)
        {
            timers.Add(new DeathTimerSnapshot
            {
                OrganType = t.OrganType,
                Cause = t.Cause,
                RemainingGameSeconds = t.RemainingGameSeconds,
                IsPaused = t.IsPaused
            });
        }

        var wearApplied = attackerWeaponWear is not null;
        var rootSpent = false;
        if (attackerWeaponWear is { } wear)
        {
            var item = wear.UpdatedItem;
            if (item.Parts.TryGetValue(item.RootPartId, out var root))
                rootSpent = root.Durability.Current01 <= 0.0;
        }

        return new CombatHitOutcome
        {
            StrikeLanded = strikeLanded,
            RawDamage = packet.RawDamage,
            StrikeIntensity = packet.StrikeIntensity,
            WeaponSurfaceHardness = packet.WeaponSurfaceHardness,
            WeaponType = packet.WeaponType,
            DamageAfterArmour = damageAfter,
            DamageForFeedback = strikeLanded ? damageAfter : 0.0,
            WoundSeverityResult = report.WoundSeverityResult,
            PenetrationDepthResult = report.PenetrationDepthResult,
            BleedRateChange = report.BleedRateChange,
            IsLethal = report.IsLethal,
            HitBodyPart = hit,
            OrgansHit = organs,
            InjuryEffectsTriggered = effects,
            ArmourBreakEntries = breaks,
            ArmourPartialCoverageBypassCount = report.ArmourPartialCoverageBypassCount,
            DeathTimersStarted = timers,
            Severance = severance,
            AttackerWeaponWearApplied = wearApplied,
            AttackerWeaponRootSpentAfterWear = rootSpent
        };
    }
}

/// <summary>
/// Result of <see cref="CombatService.ResolveCombatBatch"/> in original <paramref name="targets"/> order.
/// </summary>
public sealed class CombatBatchOutcome
{
    public IReadOnlyList<CombatHitOutcome> Hits { get; init; } = Array.Empty<CombatHitOutcome>();
}
