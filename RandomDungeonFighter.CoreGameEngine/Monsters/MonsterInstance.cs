using System;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Monsters;

/// <summary>
/// Lifecycle state of an individual monster instance.
/// </summary>
public enum MonsterState
{
    /// <summary>Alive and active in the world.</summary>
    Alive,

    /// <summary>Dead — corpse may still be visible.</summary>
    Dead
}

/// <summary>
/// AI behavioural mode that drives the monster's decision-making each tick.
/// Matches the explicit state machine defined in the Phase 1 spec (2.14.2).
/// </summary>
public enum AiBehavior
{
    /// <summary>Standing still — no threat detected, between wander decisions.</summary>
    Idle,

    /// <summary>Wandering within assigned room or corridor.</summary>
    Wander,

    /// <summary>Investigating a noise or last-known position (future-facing, kept for later).</summary>
    Investigate,

    /// <summary>Actively chasing a visible target.</summary>
    Chase,

    /// <summary>In melee range and attacking.</summary>
    Attack,

    /// <summary>Recovering stamina after combat — retreating a small distance and waiting before re-engaging.</summary>
    CombatRecovery,

    /// <summary>Searching the area after losing sight of the target (20s duration).</summary>
    Search,

    /// <summary>Returning to origin room after giving up the search.</summary>
    Return,

    /// <summary>Dead — no longer processing AI.</summary>
    Dead
}

/// <summary>
/// A single live monster in the dungeon. Extends <see cref="Character"/> for
/// identity, health, equipment, and <see cref="Combat.IDamageable"/> support.
/// Adds monster-specific spatial, AI, and animation state.
/// Position, X, Y, CollisionRadius, and SpeciesId are inherited from
/// <see cref="Physical.CreatureEntity"/> via <see cref="Character"/>.
/// <para>
/// AI state is stored in the inherited <see cref="Physical.CreatureEntity.StateController"/>
/// (<see cref="Physical.CreatureStateController"/>). The properties on this class delegate to it
/// so existing consumer code needs no changes.
/// </para>
/// </summary>
public sealed class MonsterInstance : Character
{
    public MonsterInstance()
    {
        // Every monster gets a state controller auto-created for AI use.
        StateController = new Physical.CreatureStateController
        {
            ControllerKind = Physical.CreatureStateKind.Monster
        };
        Kind = CharacterKind.Monster;
    }

    // ── Runtime properties (persisted per instance, sourced from Species profiles at spawn) ──
    public MonsterTier MonsterTier { get; set; } = MonsterTier.Normal;
    public float SpeedTilesPerSecond { get; set; } = 3f;
    public float AttackCooldownDuration { get; set; } = 1.0f;
    public float AttackRange { get; set; } = 1.5f;
    public string SpritePrefix { get; set; } = string.Empty;
    public string DeadSpritePath { get; set; } = string.Empty;
    public string LootMaterialId { get; set; } = "mat_meat";
    public int LootCount { get; set; } = 1;

    // ── Spatial (Position, X, Y, CollisionRadius inherited from WorldEntity) ──
    private int _physicalDepthLevel;
    public bool UsesPhysicalPosition { get; private set; }

    /// <summary>Logical dungeon level, independent of Z for a physical entity.</summary>
    public int DepthLevel
    {
        get => UsesPhysicalPosition ? _physicalDepthLevel : (int)Z;
        set
        {
            if (UsesPhysicalPosition) _physicalDepthLevel=value;
            else Z=value;
        }
    }

    public void SetPhysicalLocation(SpatialCoordinate position,int depthLevel,int dungeonIndex,int segmentSize)
    {
        Position=SpatialCoordinateMath.Normalize(position,segmentSize);
        UsesPhysicalPosition=true;
        _physicalDepthLevel=depthLevel;
        DungeonIndex=dungeonIndex;
    }

    /// <summary>Restore an already-normalized physical position from the additive saved encoding.</summary>
    internal void RestorePhysicalLevel(int depthLevel)
    {
        UsesPhysicalPosition=true;
        _physicalDepthLevel=depthLevel;
    }

    /// <summary>Dungeon index this monster was spawned in (for multi-dungeon isolation).</summary>
    public int DungeonIndex { get; set; }

    // ── State / AI (delegated to StateController) ───────────────────
    public MonsterState State { get; set; } = MonsterState.Alive;

    /// <summary>Current AI behavioural mode (delegates to <see cref="Physical.CreatureEntity.StateController"/>).</summary>
    public new AiBehavior Behavior
    {
        get => StateController!.Behavior;
        set => StateController!.Behavior = value;
    }

    /// <summary>Simulation tier (delegates to <see cref="Physical.CreatureEntity.StateController"/>).</summary>
    public new SimulationTier Tier
    {
        get => StateController!.Tier;
        set => StateController!.Tier = value;
    }

    /// <summary>Once activated (entered Full tier), stays Full until death or level exit (spec 2.10.2).</summary>
    public new bool EverActivated
    {
        get => StateController!.EverActivated;
        set => StateController!.EverActivated = value;
    }

    /// <summary>Cooldown timer remaining before the monster can attack again (seconds).</summary>
    public new float AttackCooldownRemaining
    {
        get => StateController!.AttackCooldownRemaining;
        set => StateController!.AttackCooldownRemaining = value;
    }

    /// <summary>Remaining time for the visual weapon swing animation (seconds).</summary>
    public new float SwingTimer
    {
        get => StateController!.SwingTimer;
        set => StateController!.SwingTimer = value;
    }

    /// <summary>Total duration of the current swing animation (seconds).</summary>
    public new float SwingDuration
    {
        get => StateController!.SwingDuration;
        set => StateController!.SwingDuration = value;
    }

    /// <summary>Time since death in seconds (used for corpse fade / cleanup).</summary>
    public new float TimeSinceDeath
    {
        get => StateController!.TimeSinceDeath;
        set => StateController!.TimeSinceDeath = value;
    }

    /// <summary>Distance accumulator for footstep sound triggering (tiles).</summary>
    public new float FootstepAccum
    {
        get => StateController!.FootstepAccum;
        set => StateController!.FootstepAccum = value;
    }

    /// <summary>Timer for the current AI state (chase timeout, search duration, etc.).</summary>
    public new float StateTimer
    {
        get => StateController!.StateTimer;
        set => StateController!.StateTimer = value;
    }

    // Stamina uses inherited Character.StaminaCurrent / StaminaMax / StaminaRegenPerSecond

    // ── Origin / spawn context (delegated to StateController) ───────
    /// <summary>Center X of the room this monster was spawned in (for room-bound wandering).</summary>
    public new float OriginRoomCenterX
    {
        get => StateController!.OriginRoomCenterX;
        set => StateController!.OriginRoomCenterX = value;
    }

    /// <summary>Center Y of the room this monster was spawned in (for room-bound wandering).</summary>
    public new float OriginRoomCenterY
    {
        get => StateController!.OriginRoomCenterY;
        set => StateController!.OriginRoomCenterY = value;
    }

    /// <summary>Radius of the origin room in tiles (for room-bound wandering).</summary>
    public new int OriginRoomRadius
    {
        get => StateController!.OriginRoomRadius;
        set => StateController!.OriginRoomRadius = value;
    }

    /// <summary>True if this monster was spawned in a corridor rather than a room.</summary>
    public new bool IsCorridorSpawn
    {
        get => StateController!.IsCorridorSpawn;
        set => StateController!.IsCorridorSpawn = value;
    }

    /// <summary>
    /// Key item ID carried by this monster (null if none). When the monster dies,
    /// this transfers to its <see cref="CorpseEntity"/>. The player can loot the
    /// key by right-clicking the corpse.
    /// </summary>
    public new EntityId? CarriedKeyId
    {
        get => StateController!.CarriedKeyId;
        set => StateController!.CarriedKeyId = value;
    }

    // ── Pathfinding (delegated to StateController) ──────────────────
    /// <summary>Current path the monster is following (tile coordinates).</summary>
    public new (int X, int Y)[]? CurrentPath
    {
        get => StateController!.CurrentPath;
        set => StateController!.CurrentPath = value;
    }

    /// <summary>Index into <see cref="CurrentPath"/> for the next waypoint.</summary>
    public new int PathIndex
    {
        get => StateController!.PathIndex;
        set => StateController!.PathIndex = value;
    }

    /// <summary>Last known position of the chase target (for investigating after losing sight).</summary>
    public new (float X, float Y)? LastKnownTargetPos
    {
        get => StateController!.LastKnownTargetPos;
        set => StateController!.LastKnownTargetPos = value;
    }

    /// <summary>
    /// Set to true when the monster takes damage. Checked by CombatRecovery
    /// to interrupt retreat and re-engage the attacker immediately.
    /// </summary>
    public new bool WasRecentlyHit
    {
        get => StateController!.WasRecentlyHit;
        set => StateController!.WasRecentlyHit = value;
    }

    // ── Overrides ───────────────────────────────────────────────────
    public override bool IsTargetable => State == MonsterState.Alive && !IsDead;

    public override double ApplyDamage(double amount)
    {
        if (State != MonsterState.Alive || amount <= 0)
            return 0;

        // Delegate to base for wound/bleed system (or direct HP if no body parts)
        var dealt = base.ApplyDamage(amount);

        // Flag for CombatRecovery to detect incoming damage and re-engage
        WasRecentlyHit = true;

        if (IsDead || Health <= 0f)
        {
            State = MonsterState.Dead;
            TimeSinceDeath = 0f;
        }

        return dealt;
    }
}
