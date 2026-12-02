using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Interfaces;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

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

    // A detached limb retains its original measured mass and identity across ownership transitions.
    public double? DetachedMass { get; init; }
    public DetachedAnatomyShape? DetachedAnatomy { get; init; }
    public double GameSecondsCreated { get; init; }
    public override double Mass => DetachedMass ?? base.Mass;
    public override double Density => Volume > 0 && DetachedMass.HasValue ? DetachedMass.Value / Volume : base.Density;

    public static HeldBodyPart? FromPlaced(PlacedObject obj)
    {
        if (obj.Category != PlacedObjectCategory.BodyPart || obj.ObjectId == Guid.Empty ||
            !Enum.TryParse<BodyPartType>(obj.PartType, out var type) || !Enum.IsDefined(type) ||
            !double.IsFinite(obj.PhysicalWidth) || obj.PhysicalWidth <= 0 ||
            !double.IsFinite(obj.PhysicalHeight) || obj.PhysicalHeight <= 0 ||
            !double.IsFinite(obj.PhysicalDepth) || obj.PhysicalDepth <= 0 ||
            !float.IsFinite(obj.Mass) || obj.Mass < 0 || obj.DetachedAnatomy is { } geometry&&!geometry.IsValid()) return null;
        return new HeldBodyPart
        {
            ObjectId = new EntityId(obj.ObjectId), DisplayName = obj.DisplayName,
            SpeciesId = obj.SpeciesId.Value, PartType = type,
            PrimaryMaterialId = obj.MaterialId, MaterialId = obj.MaterialId,
            Width = obj.PhysicalWidth, Height = obj.PhysicalHeight, Depth = obj.PhysicalDepth,
            DetachedMass = obj.Mass, GameSecondsCreated = obj.GameSecondsCreated,
            DetachedAnatomy = obj.DetachedAnatomy
        };
    }

    public PlacedObject ToPlaced(SpatialCoordinate? position = null,
        PlacedLocationContext location = PlacedLocationContext.Dungeon) => new()
    {
        ObjectId = ObjectId.Value, Category = PlacedObjectCategory.BodyPart,
        Location = location, PhysicalPosition = position, DisplayName = DisplayName,
        SpeciesId = new DefinitionId(SpeciesId), MaterialId = PrimaryMaterialId,
        PartType = PartType.ToString(), PhysicalWidth = Width, PhysicalHeight = Height,
        PhysicalDepth = Depth, Mass = (float)Mass, GameSecondsCreated = GameSecondsCreated,
        DetachedAnatomy = DetachedAnatomy,
        IsActive = true
    };

    // ── IIdentifiable ─────────────────────────────────────────────────
    EntityId IIdentifiable.Id => ObjectId;
    string IIdentifiable.Name => DisplayName;
    bool IIdentifiable.IsActive => true; // A held body part is always active while held.

    // ── IHoldable ─────────────────────────────────────────────────────
    // Width, Height, Depth, Mass, Volume, Density inherited from PhysicalBase.
}
