using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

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
        IReadOnlySet<MaterialCategory>? AllowedMaterialCategories = null,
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
        /// Material thickness for armour parts in centimetres.
        /// Drives damage reduction: thicker armour absorbs more damage.
        /// Non-armour parts (weapons, handles) default to 0.0.
        /// Typical values: cloth 0.05, leather 0.15, chain 0.2, plate 0.3.
        /// </summary>
        double Thickness = 0.0)
    {
        // Legacy authoring coordinates remain unchanged. An explicitly calibrated catalogue
        // supplies the conversion to physical metres; other definitions retain their contract.
        public double? MetresPerAuthoringUnit { get; init; }
    }

    /// <summary>
    /// Defines an attachment slot on a part.
    /// </summary>
    public sealed record AnchorDef(
        string AnchorSlotId,
        AnchorKind Kind,
        bool AllowsMultipleChildren,
        int MaxChildren,
        AnchorVisualDef? Visual = null
    );

    public sealed record SpriteRef(string AssetPath);

    public sealed record EffectBinding(
        DefinitionId EffectDefId,
        DurationSpec? DurationOverride = null);

    public sealed record DurationSpec(double Seconds, bool RefreshOnReapply);
}
