using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Physical.Equipment;

/// <summary>
/// Maps an armour item part to the body part it covers, with per-part durability tracking.
/// Each armour item may have multiple <see cref="ArmourPartCoverage"/> entries covering
/// different body parts with varying coverage percentages and thicknesses.
/// <para>
/// When durability reaches zero the part is destroyed and becomes scrap.
/// Inseparable armour with destroyed parts has coverage gaps but remains equippable.
/// </para>
/// </summary>
public sealed class ArmourPartCoverage
{
    /// <summary>
    /// Entity ID of the specific armour item part providing this coverage.
    /// Used for per-part intact checks during damage resolution.
    /// </summary>
    public EntityId ItemPartId { get; init; }

    /// <summary>Entity ID of the body part being covered.</summary>
    public EntityId BodyPartId { get; init; }

    /// <summary>
    /// Percentage of the body part surface area covered by this armour part (0.0 to 1.0).
    /// E.g. a chainmail shirt might cover 0.85 of the torso and 0.50 of each upper arm.
    /// </summary>
    public float CoveragePercent { get; init; }

    /// <summary>
    /// Material thickness at this coverage point (metres).
    /// Affects damage reduction calculations — thicker = more protection.
    /// </summary>
    public float ThicknessAtPart { get; init; }

    /// <summary>
    /// Current durability of this armour part (0.0 = destroyed, <see cref="MaxDurability"/> = pristine).
    /// </summary>
    public float Durability { get; set; }

    /// <summary>Maximum durability for this armour part.</summary>
    public float MaxDurability { get; init; }

    /// <summary>True when this armour part has been destroyed (zero durability).</summary>
    public bool IsDestroyed => Durability <= 0f;
}
