using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Items.Containers;

/// <summary>
/// Represents an item that can hold other items, bounded by volume and weight.
/// Implementations must enforce a maximum nesting depth of 10 inside <see cref="TryAdd"/>.
/// </summary>
public interface IContainer
{
    /// <summary>Maximum total volume this container can hold (litres).</summary>
    double TotalMaxVolume { get; }

    /// <summary>Maximum total weight this container can support (kg).</summary>
    double TotalMaxWeight { get; }

    /// <summary>Current occupied volume (litres).</summary>
    double CurrentVolume { get; }

    /// <summary>Current total weight of contents (kg).</summary>
    double CurrentWeight { get; }

    /// <summary>Ordered list of entity IDs currently stored in this container.</summary>
    IReadOnlyList<EntityId> Contents { get; }

    /// <summary>
    /// Attempts to add an item to this container.
    /// Returns <see langword="false"/> if adding would exceed volume or weight limits,
    /// or if the maximum nesting depth of 10 would be violated.
    /// </summary>
    bool TryAdd(EntityId itemId, double volume, double weight);

    /// <summary>
    /// Removes an item from this container.
    /// Returns <see langword="false"/> if the item was not present.
    /// </summary>
    bool Remove(EntityId itemId);
}
