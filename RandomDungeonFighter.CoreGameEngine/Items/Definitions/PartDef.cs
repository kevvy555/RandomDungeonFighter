using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Items.Definitions
{
    /// <summary>
    /// Data-driven part definition. Effects are bindings to EffectDef ids.
    /// </summary>
    public sealed record PartDef(
        DefinitionId Id,
        string DisplayName,
        PartCategory Category,
        double DefaultWidth,
        double DefaultHeight,
        double DefaultDepth,
        IReadOnlyList<AnchorDef> Anchors,
        IReadOnlyList<EffectBinding> Effects,
        SpriteRef? DefaultSprite,
        /// <summary>
        /// Optional alternate sprites (e.g. finishing blade variants). When set, one is chosen
        /// deterministically from the part instance id at render time.
        /// </summary>
        IReadOnlyList<SpriteRef>? VisualVariants = null,
        IReadOnlySet<MaterialCategory>? AllowedMaterialCategories = null,
        StructuralAssemblyRole StructuralAssemblyRole = StructuralAssemblyRole.Unspecified,
        FinishingAssemblyRole FinishingAssemblyRole = FinishingAssemblyRole.Unspecified,
        /// <summary>
        /// Damage type this part inflicts when selected as the striking contact part.
        /// Defaults to <see cref="WeaponType.Blunt"/> (handles, poles, untagged parts).
        /// </summary>
        WeaponType CombatDamageType = WeaponType.Blunt,
        /// <summary>
        /// Relative weight for contact-part selection during combat.
        /// Higher values make this part more likely to be the striking part.
        /// Weights are normalised across all parts in the weapon at runtime.
        /// Typical values: 0.8-1.0 for finishing parts, 0.2-0.3 for structural parts.
        /// </summary>
        double ContactWeight = 0.2,
        /// <summary>
        /// Material thickness for armour parts in millimetres.
        /// Drives damage reduction: thicker armour absorbs more damage.
        /// Non-armour parts (weapons, handles) default to 0.0.
        /// </summary>
        double Thickness = 0.0,
        /// <summary>
        /// Optional container capacity in litres for parts that provide storage.
        /// Null for non-container parts.
        /// </summary>
        double? CompartmentMaxVolume = null,
        /// <summary>
        /// Optional max supported weight in kilograms for container parts.
        /// Null for non-container parts.
        /// </summary>
        double? CompartmentMaxWeight = null,
        /// <summary>
        /// Body parts this container may be worn on (priority order). Null when not wearable.
        /// </summary>
        IReadOnlyList<BodyPartType>? WearableOnBodyParts = null);

    /// <summary>
    /// Defines an attachment slot on a part.
    /// </summary>
    public sealed record AnchorDef(
        string AnchorSlotId,
        AnchorKind Kind,
        bool AllowsMultipleChildren,
        int MaxChildren,
        AnchorVisualDef? Visual = null,
        /// <summary>When <see cref="Kind"/> is <see cref="AnchorKind.Grip"/>: X offset in metres from this part's layout centre (same frame as item part transforms).</summary>
        double GripLocalXMetres = 0,
        /// <summary>When <see cref="Kind"/> is <see cref="AnchorKind.Grip"/>: Y offset in metres from this part's layout centre.</summary>
        double GripLocalYMetres = 0,
        /// <summary>When multiple grip anchors exist, marks the one used for combat hitboxes and held-item draw pivot.</summary>
        bool IsPrimaryGrip = false
    );

    public sealed record SpriteRef(string AssetPath);

    public sealed record EffectBinding(
        DefinitionId EffectDefId,
        DurationSpec? DurationOverride = null);

    public sealed record DurationSpec(double Seconds, bool RefreshOnReapply);
}
