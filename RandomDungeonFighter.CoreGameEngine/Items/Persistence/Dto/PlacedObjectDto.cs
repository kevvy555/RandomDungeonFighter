using RandomDungeonFighter.CoreGameEngine.Animation;
using System;

namespace RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto;

/// <summary>
/// Serialisable representation of a <see cref="WorldObjects.PlacedObject"/>
/// for persistence in save-game documents.
/// </summary>
public sealed class PlacedObjectDto
{
    /// <summary>Unique identifier for this placed instance.</summary>
    public Guid ObjectId { get; set; }

    /// <summary>Category flags (Material, BodyPart, Item, Container, Debris) stored as int.</summary>
    public int Category { get; set; }

    /// <summary>Spatial context (Dungeon, Surface, Space, Interior) stored as int.</summary>
    public int Location { get; set; }

    // ── World Position ────────────────────────────────────────────

    /// <summary>Tile-space X position within the segment.</summary>
    public float PositionX { get; set; }

    /// <summary>Tile-space Y position within the segment.</summary>
    public float PositionY { get; set; }
    public long? SegmentX { get; set; }
    public long? SegmentY { get; set; }
    public long? SegmentZ { get; set; }
    public float LocalX { get; set; }
    public float LocalY { get; set; }
    public float LocalZ { get; set; }
    public double PhysicalWidth { get; set; }
    public double PhysicalHeight { get; set; }
    public double PhysicalDepth { get; set; }
    public DetachedAnatomyShape? DetachedAnatomy { get; set; }

    /// <summary>Vertical depth layer within a dungeon floor.</summary>
    public int DepthLevel { get; set; }

    /// <summary>Index of the dungeon this object belongs to.</summary>
    public int DungeonIndex { get; set; }

    // ── Physical ──────────────────────────────────────────────────

    /// <summary>Mass in kg.</summary>
    public float Mass { get; set; }

    /// <summary>Uniform visual scale factor.</summary>
    public float VisualScale { get; set; } = 1.0f;

    // ── Display ───────────────────────────────────────────────────

    /// <summary>Human-readable name.</summary>
    public string DisplayName { get; set; } = string.Empty;

    // ── State Flags ───────────────────────────────────────────────

    /// <summary>Whether this object is currently interactable.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>True when this object is a scrap remnant.</summary>
    public bool IsScrap { get; set; }

    /// <summary>True when full content data has not yet been loaded.</summary>
    public bool IsDeferredContent { get; set; }
    public string? DeferredContentTypeKey { get; set; }

    // ── Lifecycle ─────────────────────────────────────────────────

    /// <summary>Game-time (seconds) at which this object was placed.</summary>
    public double GameSecondsCreated { get; set; }

    /// <summary>Physical condition stored as int (Active, Damaged, Destroyed).</summary>
    public int PhysicalLifecycleState { get; set; }

    // ── Typed Links ───────────────────────────────────────────────

    /// <summary>Material definition ID string.</summary>
    public string MaterialId { get; set; } = string.Empty;

    /// <summary>Part-type string (e.g. "Blade", "Handle").</summary>
    public string PartType { get; set; } = string.Empty;

    /// <summary>Species definition ID string.</summary>
    public string SpeciesId { get; set; } = string.Empty;

    /// <summary>Linked item instance ID (for Item category).</summary>
    public Guid LinkedItemId { get; set; }

    /// <summary>Linked container instance ID (for Container category).</summary>
    public Guid LinkedContainerId { get; set; }
}
