using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Interfaces;

namespace RandomDungeonFighter.CoreGameEngine.Physical;

/// <summary>
/// Represents a severed body part that has been picked up and is being held by a creature.
/// Created when a <see cref="WorldObjects.PlacedObject"/> with category
/// <see cref="WorldObjects.PlacedObjectCategory.BodyPart"/> is picked up.
/// Extends <see cref="PhysicalBase"/> for mass/volume and implements <see cref="IHoldable"/>.
/// </summary>
public sealed class HeldBodyPart : PhysicalBase, IHoldable
{
    /// <summary>Unique instance identifier for this held body part.</summary>
    public EntityId ObjectId { get; init; }

    /// <summary>Display name shown in the player's UI (e.g. "Orc Left Hand").</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Anatomical role of this body part.</summary>
    public BodyPartType PartType { get; init; }

    /// <summary>Species identifier the part originated from.</summary>
    public string SpeciesId { get; init; } = string.Empty;

    /// <summary>Primary material this body part is made of.</summary>
    public DefinitionId PrimaryMaterialId { get; init; }

    /// <summary>
    /// Hardness of the part's surface (used for damage calculations).
    /// Bone = high, muscle/flesh = low.
    /// </summary>
    public double SurfaceHardness { get; init; }

    /// <summary>Mass in kg from world pickup (display and drop); not derived from dimensions.</summary>
    public double PickupMassKg { get; init; }

    // ── IIdentifiable ─────────────────────────────────────────────────
    EntityId IIdentifiable.Id => ObjectId;
    string IIdentifiable.Name => DisplayName;
    bool IIdentifiable.IsActive => true; // A held body part is always active while held.

    // ── IHoldable ─────────────────────────────────────────────────────
    // Width, Height, Depth, Mass, Volume, Density inherited from PhysicalBase.
}
