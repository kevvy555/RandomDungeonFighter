using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Items.Materials;

/// <summary>
/// Layer 4 material definition that bridges the raw <see cref="Definitions.MaterialDef"/> data
/// with the equipment/wear-layer system. Each material declares its wear category group,
/// fixed slot cost, and layer ordering for equip/unequip validation.
/// <para>
/// This is the class referenced by the equipment system for wear-layer calculations.
/// </para>
/// </summary>
public sealed class MaterialDefinition
{
    /// <summary>Reference to the base material definition.</summary>
    public DefinitionId MaterialId { get; init; }

    /// <summary>Display name for UI.</summary>
    public string DisplayName { get; init; } = string.Empty;

    /// <summary>
    /// The wear-layer category group this material belongs to.
    /// Determines slot cost and equip ordering.
    /// </summary>
    public MaterialCategoryGroup CategoryGroup { get; init; }

    /// <summary>
    /// Fixed number of wear slots consumed when equipped.
    /// Derived from <see cref="CategoryGroup"/>: Light=1, Medium=2, Heavy=3.
    /// </summary>
    public int SlotsConsumed => CategoryGroup.SlotCost();

    /// <summary>
    /// Integer layer ordering. Lower = closer to skin (innermost).
    /// Equip rules enforce innermost-first; unequip rules enforce outermost-first.
    /// Derived from <see cref="CategoryGroup"/>: Light=1, Medium=2, Heavy=3.
    /// </summary>
    public int LayerOrder => CategoryGroup.LayerOrder();
}
