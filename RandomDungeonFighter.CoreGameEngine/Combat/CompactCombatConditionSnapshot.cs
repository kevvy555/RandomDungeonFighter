using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Combat;

public enum CompactBloodLossState
{
    Stable,
    LosingSlowly,
    LosingModerately,
    LosingQuickly,
    CriticalLoss
}

public enum CompactRecentHitResult
{
    Miss,
    Blocked,
    Hit,
    Severed,
    Fatal
}

public enum CompactBodyPartVisibleState
{
    Healthy,
    Scratch,
    Cut,
    DeepWound,
    Severed,
    Missing
}

public enum CompactArmourState
{
    Intact,
    Damaged,
    Broken,
    Destroyed,
    Absent
}

public enum CompactInternalWarningSeverity
{
    Low,
    Medium,
    High,
    Critical,
    Fatal
}

public sealed class CompactCombatConditionSnapshot
{
    public CompactBloodSnapshot Blood { get; init; } = new();
    public CompactRecentHitSnapshot RecentHit { get; init; } = new();
    public IReadOnlyList<CompactBodyPartStateSnapshot> BodyPartStates { get; init; } = new List<CompactBodyPartStateSnapshot>();
    public IReadOnlyList<CompactInternalWarningSnapshot> InternalWarnings { get; init; } = new List<CompactInternalWarningSnapshot>();
    public IReadOnlyList<string> ActivePenalties { get; init; } = new List<string>();
    public IReadOnlyList<string> ActiveSpecialEffects { get; init; } = new List<string>();
    public CompactFatalitySnapshot Fatality { get; init; } = new();
}

public sealed class CompactBloodSnapshot
{
    public double CurrentBloodLitres { get; init; }
    public double TotalBloodLitres { get; init; }
    public double BloodRatio { get; init; }
    public double TotalBleedRateLitresPerSec { get; init; }
    public CompactBloodLossState BloodLossState { get; init; }
}

public sealed class CompactRecentHitSnapshot
{
    public bool HasRecentHit { get; init; }
    public CompactRecentHitResult LastHitResult { get; init; }
    public EntityId? LastHitBodyPartId { get; init; }
    public string LastHitBodyPart { get; init; } = "-";
    public double LastDamageAfterArmour { get; init; }
    public WoundSeverity LastWoundSeverity { get; init; }
    public double LastBleedDelta { get; init; }
    public IReadOnlyList<string> LastOrgansHit { get; init; } = new List<string>();
    public string LastArmourOutcome { get; init; } = "-";

    /// <summary>True when at least one worn armour layer was bypassed by partial coverage RNG.</summary>
    public bool LastArmourPartialCoverageBypassed { get; init; }

    public bool LastSeveranceTriggered { get; init; }
    public IReadOnlyList<string> LastSpecialEffectsTriggered { get; init; } = new List<string>();
}

/// <summary>One worn armour coverage row on a body part, inner-to-outer order for HUD.</summary>
public sealed class CompactArmourLayerSnapshot
{
    public int LayerIndex { get; init; }
    public string MaterialCategory { get; init; } = string.Empty;
    public string? PartDisplayName { get; init; }
    public string? SpriteAssetPath { get; init; }
    public float DurabilityRatio { get; init; }
    public bool IsDestroyed { get; init; }
}

public sealed class CompactBodyPartStateSnapshot
{
    public EntityId BodyPartId { get; init; }
    public BodyPartType PartType { get; init; }
    public int SideIndex { get; init; }
    public int InstanceOrdinalWithinType { get; init; }
    public string DisplayName { get; init; } = string.Empty;
    public bool IsPresent { get; init; }
    public bool IsSevered { get; init; }
    /// <summary>True when at least one armour coverage layer on this part is not destroyed.</summary>
    public bool HasArmour { get; init; }
    public CompactArmourState ArmourState { get; init; }
    /// <summary>Sum of per-coverage durability on this part when armour coverage exists; otherwise null.</summary>
    public double? ArmourDurabilityRemaining { get; init; }
    /// <summary>Sum of per-coverage max durability for the same coverage rows as <see cref="ArmourDurabilityRemaining"/>.</summary>
    public double? ArmourDurabilityMax { get; init; }
    public CompactBodyPartVisibleState WorstVisibleWoundState { get; init; }
    public bool WasRecentlyHit { get; init; }
    public double BleedRate { get; init; }
    public bool IsClickable { get; init; }
    public IReadOnlyList<CompactLinkedOrganSnapshot> LinkedOrgans { get; init; } = new List<CompactLinkedOrganSnapshot>();
    /// <summary>Worn armour layers innermost-first (same ordering as combat collection on the part).</summary>
    public IReadOnlyList<CompactArmourLayerSnapshot> ArmourLayers { get; init; } = new List<CompactArmourLayerSnapshot>();
}

public sealed class CompactLinkedOrganSnapshot
{
    public EntityId OrganBodyPartId { get; init; }
    public string OrganType { get; init; } = string.Empty;
    public float? OrganHealth { get; init; }
    public CompactInternalWarningSeverity Severity { get; init; }
    public string StateLabel { get; init; } = string.Empty;
}

public sealed class CompactInternalWarningSnapshot
{
    public string Label { get; init; } = string.Empty;
    public CompactInternalWarningSeverity Severity { get; init; }
    public string Countdown { get; init; } = string.Empty;
    public int SortPriority { get; init; }
}

public sealed class CompactFatalitySnapshot
{
    public bool HasActiveDeathTimers { get; init; }
    public IReadOnlyList<CompactDeathTimerSnapshot> DeathTimers { get; init; } = new List<CompactDeathTimerSnapshot>();
    public bool IsDying { get; init; }
    public bool IsDead { get; init; }
}

public sealed class CompactDeathTimerSnapshot
{
    public string OrganType { get; init; } = string.Empty;
    public string Cause { get; init; } = string.Empty;
    public double RemainingGameSeconds { get; init; }
    public bool IsPaused { get; init; }
}
