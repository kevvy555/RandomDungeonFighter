using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Combat;

/// <summary>
/// Records a non-armour item (ring, amulet) that survived severance intact.
/// These items remain on the <see cref="WorldObjects.PlacedObject"/> representing
/// the severed limb.
/// </summary>
public sealed class WornItemSurvivedEntry
{
    /// <summary>Entity ID of the surviving item.</summary>
    public EntityId ItemId { get; init; }

    /// <summary>Display name of the surviving item.</summary>
    public string ItemName { get; init; } = string.Empty;
}
