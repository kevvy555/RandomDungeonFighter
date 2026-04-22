namespace RandomDungeonFighter.CoreGameEngine.Physical.Equipment;

/// <summary>
/// Defines how a multi-part item is equipped and unequipped.
/// </summary>
public enum EquipMode
{
    /// <summary>
    /// Each part is equipped separately, one by one.
    /// </summary>
    Individual = 0,

    /// <summary>
    /// All parts are equipped in a single action.
    /// Individual parts can be removed (unstrapped) later.
    /// </summary>
    Separable = 1,

    /// <summary>
    /// All parts are equipped in a single action and cannot be separated without breaking.
    /// Severing rips the item -- the severed section detaches, the remainder stays but the item is damaged.
    /// Inseparable items with missing/destroyed parts can still be equipped.
    /// </summary>
    Inseparable = 2,
}
