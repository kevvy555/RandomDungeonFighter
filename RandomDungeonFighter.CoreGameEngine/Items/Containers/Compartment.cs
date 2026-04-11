using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Items.Containers;

/// <summary>
/// A discrete storage volume owned by a single <see cref="Physical.Components.ItemPartComponent"/>.
/// A container item may have multiple compartments (one per container-capable part).
/// </summary>
public sealed class Compartment
{
    // ── Identity ──────────────────────────────────────────────────────
    /// <summary>The part that provides this compartment.</summary>
    public EntityId SourcePartId { get; init; }

    /// <summary>
    /// Human-readable label (e.g. "Main Pouch", "Left Side Pocket").
    /// Suppressed in UI when the item has only one compartment.
    /// </summary>
    public string DisplayName { get; set; } = string.Empty;

    // ── Capacity ──────────────────────────────────────────────────────
    /// <summary>Maximum volume this compartment can hold (litres).</summary>
    public double MaxVolume { get; set; }

    /// <summary>Maximum weight this compartment can support (kg).</summary>
    public double MaxWeight { get; set; }

    /// <summary>Current occupied volume (litres).</summary>
    public double CurrentVolume { get; set; }

    /// <summary>Current total weight of contents (kg).</summary>
    public double CurrentWeight { get; set; }

    // ── Contents ──────────────────────────────────────────────────────
    /// <summary>Ordered list of item entity IDs currently stored here.</summary>
    public List<EntityId> Contents { get; } = new();

    // ── Physical Properties ───────────────────────────────────────────
    /// <summary>
    /// Relative access speed (1.0 = standard). Lower values mean slower retrieval
    /// (e.g. bottom of a deep bag).
    /// </summary>
    public float AccessSpeed { get; set; } = 1.0f;

    /// <summary>
    /// When <see langword="true"/>, this compartment can be detached from the parent item
    /// and placed in the world as a standalone container.
    /// Requires advanced crafting skill to create detachable compartments.
    /// </summary>
    public bool IsDetachable { get; set; }
}
