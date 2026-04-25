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
    /// Fraction of the body part covered (0.0 to 1.0). Derived from armour volume vs body part volume.
    /// </summary>
    public float CoveragePercent { get; init; }

    /// <summary>
    /// Material thickness at this coverage point in millimetres.
    /// </summary>
    public float ThicknessAtPart { get; init; }

    /// <summary>
    /// Armour part volume (m³) used for coverage and mass at this mapping.
    /// </summary>
    public double ArmourVolumeAtPart { get; init; }

    /// <summary>Armour mass (kg) at this coverage mapping: volume × material density.</summary>
    public double ArmourMassAtPart { get; init; }

    /// <summary>Material structural strength from definitions (dimensionless scale).</summary>
    public double MaterialStructuralStrength { get; init; }

    /// <summary>Material durability from definitions (dimensionless scale).</summary>
    public double MaterialDurability { get; init; }

    /// <summary>Material density (kg/m³).</summary>
    public double MaterialDensity { get; init; }

    /// <summary>
    /// Baseline protection rating at full condition (for diagnostics/UI). Combat uses live condition.
    /// </summary>
    public double ProtectionRating { get; init; }

    /// <summary>Baseline wear resistance (for diagnostics/UI).</summary>
    public double WearResistance { get; init; }

    /// <summary>
    /// Current durability of this armour part (0.0 = destroyed, <see cref="MaxDurability"/> = pristine).
    /// </summary>
    public float Durability { get; set; }

    /// <summary>Maximum durability for this armour part.</summary>
    public float MaxDurability { get; init; }

    /// <summary>True when this armour part has been destroyed (zero durability).</summary>
    public bool IsDestroyed => Durability <= 0f;
}
