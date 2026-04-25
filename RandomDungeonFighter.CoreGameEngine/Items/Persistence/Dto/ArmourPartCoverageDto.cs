namespace RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto;

/// <summary>
/// Serializable DTO for <see cref="Physical.Equipment.ArmourPartCoverage"/>.
/// Nested within <see cref="ItemDto"/> for armour items.
/// </summary>
public sealed class ArmourPartCoverageDto
{
    /// <summary>String-serialised entity ID of the armour item part providing this coverage.</summary>
    public string ItemPartId { get; set; } = string.Empty;

    /// <summary>String-serialised entity ID of the body part being covered.</summary>
    public string BodyPartId { get; set; } = string.Empty;

    /// <summary>Coverage fraction (0.0 to 1.0).</summary>
    public float CoveragePercent { get; set; }

    /// <summary>Material thickness at this coverage point (millimetres).</summary>
    public float ThicknessAtPart { get; set; }

    public double ArmourVolumeAtPart { get; set; }

    public double ArmourMassAtPart { get; set; }

    public double MaterialStructuralStrength { get; set; }

    public double MaterialDurability { get; set; }

    public double MaterialDensity { get; set; }

    public double ProtectionRating { get; set; }

    public double WearResistance { get; set; }

    /// <summary>Current durability of this armour part.</summary>
    public float CurrentDurability { get; set; }

    /// <summary>Maximum durability of this armour part.</summary>
    public float MaxDurability { get; set; }
}
