using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Combat.Motion;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Doors;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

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
    Killed,

    /// <summary>Equipped weapon cannot be used (broken or root durability spent).</summary>
    WeaponBroken
}

/// <summary>
/// Player-initiated melee vs nearest monsters (dungeon or arena).
/// </summary>
public sealed class PlayerMeleeAttackRequest
{
    public CreatureEntity Attacker { get; init; } = null!;
    public float AttackerFacingRadians { get; init; }

    public float PlayerAbsX { get; init; }
    public float PlayerAbsY { get; init; }
    public long PlayerAbsZ { get; init; }
    public int DepthLevel { get; init; }

    public float? WeaponOriginWorldX { get; init; }
    public float? WeaponOriginWorldY { get; init; }

    public int PlayerDungeonIndex { get; init; } = -1;

    public VoxelGeometryState? Geometry { get; init; }
    public DoorManager? Doors { get; init; }

    /// <summary>Weapon reach in world tiles (same as existing melee pipeline).</summary>
    public float WeaponReachTiles { get; init; }

    public MeleeSwingShape SwingShape { get; init; }
    public MeleeShapeGeometry ShapeGeometry { get; init; }

    public AttackHeightAim HeightAim { get; init; }
    public PostureModifier Posture { get; init; }

    /// <summary>Monsters already processed this attack window (e.g. whirl once-per-target).</summary>
    public IReadOnlyCollection<EntityId>? ExcludedDefenderIds { get; init; }

    public PlacedLocationContext DropLocation { get; init; } = PlacedLocationContext.Dungeon;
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

    /// <summary>Monster ids that received a successful damaging pipeline this resolve (for exclusion tracking).</summary>
    public IReadOnlyList<EntityId> NewlyHitDefenderIds { get; init; } = Array.Empty<EntityId>();

    /// <summary>True when the final swing reduced the held weapon to scrap and dropped it.</summary>
    public bool AttackerWeaponDroppedAsScrap { get; init; }
}

/// <summary>
/// Monster-initiated melee vs the player character.
/// </summary>
public sealed class MonsterMeleeAttackRequest
{
    public MonsterInstance Attacker { get; init; } = null!;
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

    public float WeaponReachTiles { get; init; }
    public MeleeSwingShape SwingShape { get; init; }
    public MeleeShapeGeometry ShapeGeometry { get; init; }
    public AttackHeightAim HeightAim { get; init; }
    public PostureModifier Posture { get; init; }

    public PlacedLocationContext DropLocation { get; init; } = PlacedLocationContext.Dungeon;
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

/// <summary>
/// Single definition of whether an equipped item can be used for creature-vs-creature melee.
/// Aligns HUD, swing preconditions, and post-wear scrap handling.
/// </summary>
public static class WeaponMeleeUsability
{
    /// <summary>
    /// Returns false when the item must not deal melee hits: lifecycle broken, missing root,
    /// or root structural durability is fully spent.
    /// </summary>
    public static bool IsWeaponUsableForMelee(ItemInstance? weapon)
    {
        if (weapon is null)
            return false;
        if (weapon.LifecycleState == ItemLifecycleState.Broken)
            return false;
        if (!weapon.Parts.TryGetValue(weapon.RootPartId, out var root))
            return false;
        return root.Durability.Current01 > 0.0;
    }
}
