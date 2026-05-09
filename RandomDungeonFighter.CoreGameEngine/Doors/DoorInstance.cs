using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using System;

namespace RandomDungeonFighter.CoreGameEngine.Doors;

// ──────────────────────────────────────────────────────────────
//  Enums
// ──────────────────────────────────────────────────────────────

/// <summary>Lifecycle state of a door.</summary>
public enum DoorState
{
    /// <summary>Door is fully closed and blocking movement.</summary>
    Closed,

    /// <summary>Door is in the process of swinging open.</summary>
    Opening,

    /// <summary>Door is fully open and not blocking movement at the doorway.</summary>
    Open,

    /// <summary>Door is in the process of swinging closed.</summary>
    Closing,

    /// <summary>Door has been destroyed and is no longer present.</summary>
    Destroyed
}

/// <summary>
/// Which side of the doorway the hinge is attached to.
/// Determined once per dungeon level during generation.
/// For double doors, <see cref="Left"/> and <see cref="Right"/> identify each leaf.
/// </summary>
public enum DoorHingeSide
{
    /// <summary>Hinge is on the room side of the doorway (single door).</summary>
    RoomSide,

    /// <summary>Hinge is on the corridor side of the doorway (single door).</summary>
    CorridorSide,

    /// <summary>This is the left leaf of a double door (hinge on the left edge).</summary>
    Left,

    /// <summary>This is the right leaf of a double door (hinge on the right edge).</summary>
    Right
}

/// <summary>
/// Default swing direction for single doors on a dungeon level.
/// Determined once per dungeon level during generation.
/// Double doors always swing symmetrically regardless of this value.
/// </summary>
public enum DoorSwingDirection
{
    /// <summary>Door swings to the left (counterclockwise when viewed from above).</summary>
    Left,

    /// <summary>Door swings to the right (clockwise when viewed from above).</summary>
    Right
}

/// <summary>
/// User-selectable door swing mode that controls whether doors on a level
/// swing both ways (push from either side) or only one way.
/// </summary>
public enum DoorSwingMode
{
    /// <summary>Doors always swing both ways (push from either side).</summary>
    BothWays,

    /// <summary>Doors always swing only one way (push from face side only).</summary>
    OneWay,

    /// <summary>Per level, randomly chosen to be either BothWays or OneWay.</summary>
    Random
}

// ──────────────────────────────────────────────────────────────
//  DoorInstance
// ──────────────────────────────────────────────────────────────

/// <summary>
/// A single physical door leaf (panel) in the dungeon. Implements <see cref="IDamageable"/>
/// so it integrates with the standard combat resolution pipeline.
/// <para>
/// A 1–2 tile doorway contains one <see cref="DoorInstance"/>.
/// A 3+ tile doorway contains two paired instances (symmetric double door).
/// </para>
/// </summary>
public sealed class DoorInstance : IDamageable
{
    // ── Identity ────────────────────────────────────────────────
    /// <summary>Unique door identifier.</summary>
    public EntityId DoorId { get; }

    /// <summary>Dungeon generation structure ID for this door.</summary>
    public int StructureId { get; init; }

    // ── Position ────────────────────────────────────────────────
    /// <summary>
    /// Universal position of the door's centre tile.
    /// AbsX, AbsY, AbsZ are convenience accessors over the segment address components.
    /// Doors use <see cref="SegmentAddress"/> for the absolute tile address and
    /// <see cref="LocalPosition.Zero"/> as the local offset.
    /// </summary>
    public SpatialCoordinate Position { get; init; } = SpatialCoordinate.None;

    /// <summary>Absolute tile X of the door's center position (delegates to <see cref="Position"/>).</summary>
    public long AbsX => Position.Segment.SegX;

    /// <summary>Absolute tile Y of the door's center position (delegates to <see cref="Position"/>).</summary>
    public long AbsY => Position.Segment.SegY;

    /// <summary>Absolute Z level (delegates to <see cref="Position"/>).</summary>
    public long AbsZ => Position.Segment.SegZ;

    /// <summary>Width of this door leaf in tiles.</summary>
    public int Width { get; init; }

    /// <summary>Which cardinal direction the door faces (perpendicular to the wall).</summary>
    public CardinalDirection FaceDirection { get; init; }

    // ── Swing configuration ─────────────────────────────────────
    /// <summary>Which side of the doorway the hinge is on.</summary>
    public DoorHingeSide HingeSide { get; init; }

    /// <summary>Whether this door swings left or right.</summary>
    public DoorSwingDirection SwingDirection { get; set; }

    /// <summary>
    /// When true the door can swing in both directions (push from either side).
    /// When false the door only swings in <see cref="SwingDirection"/> and blocks
    /// from the opposite side like a wall.
    /// </summary>
    public bool IsTwoWaySwing { get; init; }

    /// <summary>Maximum swing arc in degrees (typically 180).</summary>
    public float MaxSwingDegrees { get; init; } = 180f;

    /// <summary>Swing animation speed in degrees per second (for click-to-open / monster-open).</summary>
    public float SwingSpeedDegreesPerSecond { get; init; } = 120f;

    // ── State ───────────────────────────────────────────────────
    /// <summary>Current lifecycle state of the door.</summary>
    public DoorState State { get; set; } = DoorState.Closed;

    /// <summary>Whether the door is locked (requires a key to unlock).</summary>
    public bool IsLocked { get; set; }

    /// <summary>Current swing angle in degrees (0 = fully closed).</summary>
    public float CurrentAngleDegrees { get; set; }

    /// <summary>Target angle the door is animating toward (used during Opening/Closing).</summary>
    public float TargetAngleDegrees { get; set; }

    /// <summary>
    /// When true, the door is being opened via right-click (smooth animation to full swing).
    /// Push-to-open logic yields to this animation until it completes.
    /// </summary>
    public bool IsClickOpening { get; set; }

    // ── Lock / Key ──────────────────────────────────────────────
    /// <summary>
    /// The <see cref="EntityId"/> of the key item that unlocks this door.
    /// Null if the door is not lockable or has already been unlocked.
    /// </summary>
    public EntityId? LinkedKeyId { get; set; }

    // ── Material / Durability ───────────────────────────────────
    /// <summary>Material of the door (e.g. mat_wood, mat_iron).</summary>
    public DefinitionId MaterialId { get; init; }

    /// <summary>Current durability remaining. When this reaches 0 the door is destroyed.</summary>
    public double Durability { get; set; }

    /// <summary>Maximum durability derived from the door's material.</summary>
    public double MaxDurability { get; init; }

    /// <summary>Surface hardness from the door's material (StructuralStrength). Causes weapon wear.</summary>
    public double MaterialSurfaceHardness { get; init; }

    // ── Double-door pairing ─────────────────────────────────────
    /// <summary>True if this is one leaf of a double door (doorway width 3+).</summary>
    public bool IsDoubleLeaf { get; init; }

    /// <summary>The <see cref="DoorId"/> of the other leaf in a double door. Null for single doors.</summary>
    public EntityId? PairedDoorId { get; init; }

    // ── Constructor ─────────────────────────────────────────────

    public DoorInstance(EntityId doorId)
    {
        DoorId = doorId;
    }

    // ── Convenience ─────────────────────────────────────────────

    /// <summary>True when the door blocks movement and LOS (closed or mid-swing at source tile).</summary>
    public bool IsBlocking => State == DoorState.Closed || State == DoorState.Opening || State == DoorState.Closing;

    /// <summary>True when the door still exists in the world (not destroyed).</summary>
    public bool IsAlive => State != DoorState.Destroyed;

    // ── IDamageable ─────────────────────────────────────────────

    EntityId IDamageable.DamageableId => DoorId;

    double IDamageable.SurfaceHardness => MaterialSurfaceHardness;

    double IDamageable.CurrentHealth => Durability;

    double IDamageable.MaxHealth => MaxDurability;

    bool IDamageable.IsTargetable => IsAlive;

    DamageableKind IDamageable.Kind => DamageableKind.WorldEntity;

    /// <summary>
    /// Applies raw damage to the door's durability. Returns the actual damage dealt.
    /// When durability reaches 0 the door transitions to <see cref="DoorState.Destroyed"/>.
    /// </summary>
    public double ApplyDamage(double amount)
    {
        if (!IsAlive || amount <= 0)
            return 0;

        var before = Durability;
        var dealt = Math.Min(amount, before);
        Durability = before - dealt;

        if (Durability <= 0)
        {
            Durability = 0;
            State = DoorState.Destroyed;
        }

        return dealt;
    }
}
