using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Doors;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Combat;

/// <summary>
/// High-level melee strike classification for shared player/monster feedback and logic.
/// </summary>
public enum MeleeStrikeOutcomeKind
{
    /// <summary>No valid defender in range (or dungeon index mismatch).</summary>
    NoTargetInRange,

    /// <summary>Line of sight blocked by terrain, doors, or equivalent.</summary>
    LineOfSightBlocked,

    /// <summary>Hit chance roll failed before damage pipeline.</summary>
    PreRollMiss,

    /// <summary>Pipeline ran but no strike connected to a body part.</summary>
    StrikeResolvedNoContact,

    /// <summary>Strike landed but post-armour damage is zero (e.g. absorbed).</summary>
    LandedNoDamage,

    /// <summary>Damage applied after armour.</summary>
    Damaged,

    /// <summary>Severance outcome from the pipeline.</summary>
    Severed,

    /// <summary>Defender died from this strike.</summary>
    Killed
}

/// <summary>
/// Player-initiated melee vs nearest monster (dungeon or arena).
/// Attacker stats, injury modifiers, and combat source are read from <see cref="Attacker"/>.
/// </summary>
public sealed class PlayerMeleeAttackRequest
{
    public CreatureEntity Attacker { get; init; } = null!;
    public MeleeSwingType SwingType { get; init; } = MeleeSwingType.Forward;
    public float AttackerFacingRadians { get; init; }

    public float PlayerAbsX { get; init; }
    public float PlayerAbsY { get; init; }
    public long PlayerAbsZ { get; init; }
    public int DepthLevel { get; init; }

    /// <summary>
    /// Optional world tile position of the weapon root (grip / item origin). When unset, <see cref="PlayerAbsX"/> / <see cref="PlayerAbsY"/> are used for melee volumes.
    /// </summary>
    public float? WeaponOriginWorldX { get; init; }

    /// <summary>See <see cref="WeaponOriginWorldX"/>.</summary>
    public float? WeaponOriginWorldY { get; init; }

    /// <summary>When &gt;= 0, only monsters with this <see cref="MonsterInstance.DungeonIndex"/> are valid.</summary>
    public int PlayerDungeonIndex { get; init; } = -1;

    public VoxelGeometryState? Geometry { get; init; }
    public DoorManager? Doors { get; init; }

    /// <summary>
    /// Normalized time along the swing clip (0..1) for combat channel sampling. When null and channels are enabled,
    /// hitboxes use legacy weapon orientation (integration tests and non-animated resolves).
    /// </summary>
    public float? SwingTimelinePhase01 { get; init; }
}

/// <summary>
/// Result of <see cref="CreatureMeleeCombatService.ResolvePlayerVsNearestMonster"/>.
/// </summary>
public sealed class PlayerMeleeAttackResult
{
    public MeleeStrikeOutcomeKind Kind { get; init; }
    public MonsterInstance? Monster { get; init; }
    public EntityId ContactedWeaponPartId { get; init; }
    public double FeedbackDamage { get; init; }
    public float FeedbackWorldX { get; init; }
    public float FeedbackWorldY { get; init; }
    public CombatHitOutcome? HitOutcome { get; init; }
    public IReadOnlyList<SeveredLimbInfo>? SeveredParts { get; init; }
    public IReadOnlyList<PlayerMeleeTargetOutcome> TargetOutcomes { get; init; } = Array.Empty<PlayerMeleeTargetOutcome>();

    /// <summary>True when a monster was in range and LOS allowed a strike attempt (hit or pre-roll miss).</summary>
    public bool ConsumedSwingAtTarget { get; init; }
}

/// <summary>
/// Monster-initiated melee vs the player character.
/// The service builds and scales the attack internally via <c>BuildCreatureAttack</c>.
/// Species definition for the defender is resolved internally via <c>SpeciesDefinitionStore</c>.
/// </summary>
public sealed class MonsterMeleeAttackRequest
{
    public MonsterInstance Attacker { get; init; } = null!;
    public MeleeSwingType SwingType { get; init; } = MeleeSwingType.Forward;
    public float AttackerFacingRadians { get; init; } = float.NaN;
    public Character Player { get; init; } = null!;
    public float DefenderFacingRadians { get; init; } = float.NaN;
    public float PlayerAbsX { get; init; }
    public float PlayerAbsY { get; init; }
    public long PlayerAbsZ { get; init; }
    public int DepthLevel { get; init; }
    public int PlayerDungeonIndex { get; init; } = -1;
    public VoxelGeometryState? Geometry { get; init; }
    public DoorManager? Doors { get; init; }

    /// <summary>Normalized swing clip time (0..1) for weapon channel sampling; null uses legacy orientation.</summary>
    public float? SwingTimelinePhase01 { get; init; }
}

/// <summary>
/// Result of <see cref="CreatureMeleeCombatService.ResolveMonsterVsPlayer"/>.
/// </summary>
public sealed class MonsterMeleeAttackResult
{
    public MeleeStrikeOutcomeKind Kind { get; init; }
    public CombatHitOutcome? HitOutcome { get; init; }
    public EntityId ContactedWeaponPartId { get; init; }
    public double FeedbackDamage { get; init; }
    public float FeedbackWorldX { get; init; }
    public float FeedbackWorldY { get; init; }
    public IReadOnlyList<SeveredLimbInfo>? SeveredParts { get; init; }

    /// <summary>Normalized knockback from attacker toward player, scaled by <see cref="MonsterAI.KnockbackDistance"/>.</summary>
    public float KnockbackDeltaX { get; init; }
    public float KnockbackDeltaY { get; init; }
}

/// <summary>
/// Per-defender outcome when a player swing contacts multiple monsters in one resolve step.
/// </summary>
public sealed class PlayerMeleeTargetOutcome
{
    public MonsterInstance Monster { get; init; } = null!;
    public MeleeStrikeOutcomeKind Kind { get; init; }
    public EntityId ContactedWeaponPartId { get; init; }
    public double FeedbackDamage { get; init; }
    public float FeedbackWorldX { get; init; }
    public float FeedbackWorldY { get; init; }
    public CombatHitOutcome? HitOutcome { get; init; }
    public IReadOnlyList<SeveredLimbInfo>? SeveredParts { get; init; }
}
