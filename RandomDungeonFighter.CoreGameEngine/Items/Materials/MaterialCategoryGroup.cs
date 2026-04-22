namespace RandomDungeonFighter.CoreGameEngine.Items.Materials;

/// <summary>
/// Categorises materials into wear-layer groups that determine slot cost and equip ordering.
/// <para>
/// Slot costs are fixed: Light = 1, Medium = 2, Heavy = 3.
/// Default <see cref="Physical.Species.BodyPartWearCapability.MaxWearSlots"/> is 6,
/// so Cloth(1) + Leather(2) + Metal(3) = 6 fills a standard body part completely.
/// </para>
/// </summary>
public enum MaterialCategoryGroup
{
    /// <summary>
    /// Light materials (cloth, silk). Slot cost = 1, LayerOrder = 1 (innermost).
    /// </summary>
    LightLayer = 1,

    /// <summary>
    /// Medium materials (leather, hide). Slot cost = 2, LayerOrder = 2.
    /// </summary>
    MediumLayer = 2,

    /// <summary>
    /// Heavy materials (metal, plate). Slot cost = 3, LayerOrder = 3 (outermost).
    /// </summary>
    HeavyLayer = 3,
}

/// <summary>
/// Extension methods for <see cref="MaterialCategoryGroup"/>.
/// </summary>
public static class MaterialCategoryGroupExtensions
{
    /// <summary>
    /// Returns the fixed slot cost for this category group.
    /// Light = 1, Medium = 2, Heavy = 3.
    /// </summary>
    public static int SlotCost(this MaterialCategoryGroup group) => (int)group;

    /// <summary>
    /// Returns the layer ordering value. Lower = closer to skin (innermost).
    /// Light = 1, Medium = 2, Heavy = 3.
    /// </summary>
    public static int LayerOrder(this MaterialCategoryGroup group) => (int)group;
}
