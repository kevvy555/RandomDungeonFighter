using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Physical.Equipment;

/// <summary>
/// Represents a single item worn on a body part at a specific wear layer.
/// Each body part can have multiple <see cref="WornItemEntry"/> instances
/// stacked according to layer ordering rules.
/// </summary>
public sealed class WornItemEntry
{
    /// <summary>The entity ID of the worn item.</summary>
    public EntityId ItemId { get; init; }

    /// <summary>
    /// The entity ID of the specific armour/clothing part covering this body part.
    /// Used for per-part intact-check (e.g. the chest piece of a full suit of armour).
    /// </summary>
    public EntityId ItemPartId { get; init; }

    /// <summary>
    /// Layer index on this body part. 0 = innermost (skin-adjacent), higher = outermost.
    /// Layer ordering rules are enforced by <see cref="EquipService"/>.
    /// </summary>
    public int LayerIndex { get; init; }

    /// <summary>
    /// Material category of this worn item (e.g. "Cloth", "Leather", "Metal").
    /// Drives slot cost calculations and layer ordering validation.
    /// </summary>
    public string MaterialCategory { get; init; } = string.Empty;
}
