using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;

namespace RandomDungeonFighter.CoreGameEngine.Items.Containers;

/// <summary>
/// Higher-level container operations: content queries, best-container selection,
/// and item transfer between containers. Works with <see cref="IContainer"/>
/// implementations and <see cref="Compartment"/>-based storage on item parts.
/// </summary>
public sealed class ContainerService
{
    private readonly ItemStorageService _itemStorage;

    public ContainerService(ItemStorageService itemStorage)
    {
        _itemStorage = itemStorage ?? throw new ArgumentNullException(nameof(itemStorage));
    }

    /// <summary>
    /// Returns all <see cref="ItemInstance"/> objects stored in the given container,
    /// resolved from <see cref="ItemStorageService"/>. Items that cannot be resolved
    /// are silently skipped (they may have been deleted or not yet persisted).
    /// </summary>
    public List<ItemInstance> GetAllContents(IContainer container)
    {
        if (container is null)
            throw new ArgumentNullException(nameof(container));

        var results = new List<ItemInstance>();
        foreach (var entityId in container.Contents)
        {
            var item = _itemStorage.GetItem(entityId);
            if (item is not null)
                results.Add(item);
        }

        return results;
    }

    /// <summary>
    /// Finds the container compartment on items held/worn by the creature that has
    /// the most remaining volume. Returns <see langword="null"/> if the creature
    /// carries no container items or all compartments are full.
    /// </summary>
    /// <remarks>
    /// Searches held items first (hands), then worn items on all body parts.
    /// Only considers compartments that have non-zero remaining volume.
    /// </remarks>
    public Compartment? FindBestContainer(CreatureEntity creature)
    {
        if (creature is null)
            throw new ArgumentNullException(nameof(creature));

        Compartment? best = null;
        double bestRemaining = 0.0;

        foreach (var bodyPart in creature.BodyParts)
        {
            // Check held item
            if (bodyPart.HeldItemId is not null)
            {
                CheckItemCompartments(bodyPart.HeldItemId.Value, ref best, ref bestRemaining);
            }

            // Check worn items
            foreach (var worn in bodyPart.WornItems)
            {
                CheckItemCompartments(worn.ItemId, ref best, ref bestRemaining);
            }
        }

        return best;
    }

    /// <summary>
    /// Transfers an item from one container to another. Removes the item from
    /// <paramref name="source"/>, then adds it to <paramref name="destination"/>.
    /// If the destination cannot accept the item (volume/weight limits), the item
    /// is returned to the source and the method returns <see langword="false"/>.
    /// </summary>
    public bool TransferItem(IContainer source, IContainer destination, EntityId itemId)
    {
        if (source is null) throw new ArgumentNullException(nameof(source));
        if (destination is null) throw new ArgumentNullException(nameof(destination));

        var item = _itemStorage.GetItem(itemId);
        if (item is null)
            return false;

        if (!source.Remove(itemId))
            return false;

        var (volume, weight) = ComputeItemVolumeAndWeight(item);

        if (!destination.TryAdd(itemId, volume, weight))
        {
            // Rollback: put the item back in the source
            source.TryAdd(itemId, volume, weight);
            return false;
        }

        return true;
    }

    /// <summary>
    /// Computes the total volume (litres) and weight (kg) of an item by summing
    /// across all its parts.
    /// </summary>
    private static (double VolumeLitres, double WeightKg) ComputeItemVolumeAndWeight(ItemInstance item)
    {
        double totalVolume = 0.0;
        double totalWeight = 0.0;

        foreach (var (_, part) in item.Parts)
        {
            // PhysicalBase.Volume is in m³; convert to litres (1 m³ = 1000 L)
            totalVolume += part.Volume * 1000.0;
            totalWeight += part.Mass;
        }

        return (totalVolume, totalWeight);
    }

    /// <summary>
    /// Inspects all compartments on the item identified by <paramref name="itemId"/>
    /// and updates the best candidate if a compartment has more remaining volume.
    /// </summary>
    private void CheckItemCompartments(EntityId itemId, ref Compartment? best, ref double bestRemaining)
    {
        var item = _itemStorage.GetItem(itemId);
        if (item is null)
            return;

        foreach (var (_, part) in item.Parts)
        {
            if (part.Compartment is null)
                continue;

            double remaining = part.Compartment.MaxVolume - part.Compartment.CurrentVolume;
            if (remaining > bestRemaining)
            {
                best = part.Compartment;
                bestRemaining = remaining;
            }
        }
    }
}
