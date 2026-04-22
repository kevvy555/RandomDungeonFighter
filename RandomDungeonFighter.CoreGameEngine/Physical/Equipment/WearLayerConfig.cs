namespace RandomDungeonFighter.CoreGameEngine.Physical.Equipment;

/// <summary>
/// Per-material wear layer configuration. Provides a lookup for layer cost
/// and ordering based on the material category assigned to a worn item.
/// <para>
/// Fixed costs per <see cref="Items.Materials.MaterialCategoryGroup"/>:
/// LightLayer (cloth) = 1 slot, MediumLayer (leather) = 2 slots, HeavyLayer (metal) = 3 slots.
/// Ordering: Light before Medium before Heavy (innermost to outermost).
/// </para>
/// </summary>
public sealed class WearLayerConfig
{
    /// <summary>Material category identifier (e.g. "Cloth", "Leather", "Metal").</summary>
    public string MaterialCategory { get; init; } = string.Empty;

    /// <summary>Number of wear slots consumed by this layer.</summary>
    public int SlotCost { get; init; }

    /// <summary>
    /// Layer ordering integer. Lower = closer to skin.
    /// Equip validates new layer >= max existing; unequip validates item is outermost.
    /// </summary>
    public int LayerOrder { get; init; }

    /// <summary>Predefined configuration for cloth/light materials.</summary>
    public static readonly WearLayerConfig Light = new() { MaterialCategory = "Cloth", SlotCost = 1, LayerOrder = 1 };

    /// <summary>Predefined configuration for leather/medium materials.</summary>
    public static readonly WearLayerConfig Medium = new() { MaterialCategory = "Leather", SlotCost = 2, LayerOrder = 2 };

    /// <summary>Predefined configuration for metal/heavy materials.</summary>
    public static readonly WearLayerConfig Heavy = new() { MaterialCategory = "Metal", SlotCost = 3, LayerOrder = 3 };
}
