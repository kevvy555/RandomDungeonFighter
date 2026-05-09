using System;
using RandomDungeonFighter.CoreGameEngine.Items;
using RandomDungeonFighter.CoreGameEngine.Items.Assembly;
using RandomDungeonFighter.CoreGameEngine.Items.Utilities;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;

using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.ContentProviders;
using RandomDungeonFighter.CoreGameEngine.World.Navigation;
using RandomDungeonFighter.CoreGameEngine.World.Adapters;
namespace RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

/// <summary>
/// Lightweight runtime proxy representing any discrete object present in the game world.
/// <para>
/// <b>Not persisted directly</b> — reconstituted at load time from typed persistence lists
/// (item DTOs, body-part DTOs, scrap DTOs, etc.).
/// </para>
/// </summary>
public sealed class PlacedObject
{
    // ── Identity ─────────────────────────────────────────────────────
    /// <summary>Unique identifier for this placed instance.</summary>
    public Guid ObjectId { get; init; }

    /// <summary>Broad category flags (Material, Item, Container, BodyPart, Debris).</summary>
    public PlacedObjectCategory Category { get; set; }

    /// <summary>Spatial context in which this object exists.</summary>
    public PlacedLocationContext Location { get; set; }

    // ── World Position ────────────────────────────────────────────────
    /// <summary>
    /// Position within the current segment (tile-space X/Y; Z ignored for 2-D dungeon floors).
    /// </summary>
    public LocalPosition Position { get; set; }

    /// <summary>Vertical depth layer within a dungeon floor (0 = ground level).</summary>
    public int DepthLevel { get; set; }

    /// <summary>Index of the dungeon this object belongs to.</summary>
    public int DungeonIndex { get; set; }

    // ── Physical ──────────────────────────────────────────────────────
    /// <summary>Mass in kg (snapshot at the time of placement or scrap creation).</summary>
    public float Mass { get; set; }

    /// <summary>Uniform visual scale factor applied during rendering.</summary>
    public float VisualScale { get; set; } = 1.0f;

    // ── Display ───────────────────────────────────────────────────────
    /// <summary>Human-readable name shown to the player.</summary>
    public string DisplayName { get; set; } = string.Empty;

    // ── State Flags ───────────────────────────────────────────────────
    /// <summary>Whether this object is currently interactable.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>True when this object is a scrap remnant of a destroyed item.</summary>
    public bool IsScrap { get; set; }

    /// <summary>
    /// True when full content data has not yet been loaded (deferred-load optimisation).
    /// </summary>
    public bool IsDeferredContent { get; set; }

    // ── Lifecycle ─────────────────────────────────────────────────────
    /// <summary>Game-time (in seconds) at which this object was created or placed.</summary>
    public double GameSecondsCreated { get; set; }

    /// <summary>Physical condition of this object.</summary>
    public LifecycleState PhysicalLifecycleState { get; set; } = LifecycleState.Active;

    // ── Typed Links ───────────────────────────────────────────────────
    /// <summary>Material identifier (relevant for Material and Debris categories).</summary>
    public DefinitionId MaterialId { get; set; }

    /// <summary>Part-type string from the part definition (e.g. "Blade", "Handle").</summary>
    public string PartType { get; set; } = string.Empty;

    /// <summary>Species identifier (relevant for BodyPart category).</summary>
    public DefinitionId SpeciesId { get; set; }

    /// <summary>Item instance ID this proxy represents (relevant for Item category).</summary>
    public EntityId LinkedItemId { get; set; }

    /// <summary>Container instance ID this proxy represents (relevant for Container category).</summary>
    public EntityId LinkedContainerId { get; set; }
}
