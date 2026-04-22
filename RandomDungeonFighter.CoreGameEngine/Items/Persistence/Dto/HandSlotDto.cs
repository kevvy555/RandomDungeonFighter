namespace RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto;

/// <summary>
/// Persistence DTO for a single creature hand slot.
/// </summary>
public sealed class HandSlotDto
{
    /// <summary>Zero-based index of this hand.</summary>
    public int SlotIndex { get; set; }

    /// <summary>Equipped item ID (weapon/tool), or null if empty.</summary>
    public string? EquippedItemId { get; set; }

    /// <summary>Loosely held item ID, or null if empty.</summary>
    public string? HeldItemId { get; set; }
}
