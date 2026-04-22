namespace RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto;

/// <summary>
/// Serializable DTO for a single worn item on a body part.
/// Stored within <see cref="RandomDungeonFighter.CoreGameEngine.Models.BodyPartDto.WornItems"/>.
/// </summary>
public sealed class WornItemEntryDto
{
    /// <summary>String-serialised entity ID of the worn item.</summary>
    public string ItemId { get; set; } = string.Empty;

    /// <summary>String-serialised entity ID of the specific armour part covering this body part.</summary>
    public string ItemPartId { get; set; } = string.Empty;

    /// <summary>Layer index on this body part (0 = innermost).</summary>
    public int LayerIndex { get; set; }

    /// <summary>Material category of this worn item (e.g. "Cloth", "Leather", "Metal").</summary>
    public string MaterialCategory { get; set; } = string.Empty;
}
