using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Services;

namespace RandomDungeonFighter.CoreGameEngine.Items.Containers;

/// <summary>
/// Higher-level container operations: content queries, best-container selection,
/// and item transfer between containers. Works with <see cref="IContainer"/>
/// implementations and <see cref="Compartment"/>-based storage on item parts.
/// </summary>
public sealed class ContainerService
{
    private readonly ItemStorageService _itemStorage;

    private readonly Func<DefinitionId,double>? _density;

    public ContainerService(ItemStorageService itemStorage, Func<DefinitionId,double>? density = null)
    {
        _itemStorage = itemStorage ?? throw new ArgumentNullException(nameof(itemStorage));
        _density = density;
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

        return CarriedCompartments(creature)
            .Select(x => x.Compartment)
            .Where(c => c.MaxVolume > c.CurrentVolume)
            .OrderByDescending(c => c.MaxVolume - c.CurrentVolume).FirstOrDefault();
    }

    public bool TryStoreInCarriedCompartment(CreatureEntity creature, ItemInstance item)
    {
        var carried=CarriedCompartments(creature).ToArray();
        if (carried.Any(x=>x.Item.ItemId!=item.ItemId&&x.Compartment.Contents.Contains(item.ItemId))) return true;
        if (!TryMeasure(item,out var volume,out var weight,out var descendants)) return false;
        var target=carried.Where(x=>x.Item.ItemId!=item.ItemId&&!descendants.Contains(x.Item.ItemId)&&
                x.Compartment.MaxVolume-x.Compartment.CurrentVolume>=volume&&
                x.Compartment.MaxWeight-x.Compartment.CurrentWeight>=weight)
            .OrderByDescending(x=>x.Compartment.MaxVolume-x.Compartment.CurrentVolume)
            .FirstOrDefault();
        if(target.Compartment is null)return false;
        target.Compartment.Contents.Add(item.ItemId);
        target.Compartment.CurrentVolume+=volume;
        target.Compartment.CurrentWeight+=weight;
        _itemStorage.StoreItem(target.Item);
        return true;
    }

    /// <summary>Remove a direct carried-compartment reference without deleting the item instance.</summary>
    public bool TryDetachFromCarriedCompartment(CreatureEntity creature,ItemInstance item)
    {
        var target=CarriedCompartments(creature).FirstOrDefault(x=>x.Compartment.Contents.Contains(item.ItemId));
        if(target.Compartment is null||!TryMeasure(item,out var volume,out var weight,out _))return false;
        target.Compartment.Contents.Remove(item.ItemId);
        target.Compartment.CurrentVolume=Math.Max(0,target.Compartment.CurrentVolume-volume);
        target.Compartment.CurrentWeight=Math.Max(0,target.Compartment.CurrentWeight-weight);
        _itemStorage.StoreItem(target.Item);
        return true;
    }

    private IEnumerable<(ItemInstance Item,Compartment Compartment)> CarriedCompartments(CreatureEntity creature)
    {
        var detached=creature.BodyParts.Any(p=>p.IsSevered)?CreatureRigLayout.Build(creature.BodyParts).GetDetachedPartIds():null;
        var ids=new HashSet<EntityId>();
        foreach(var part in creature.BodyParts)
        {
            if(part.IsSevered||detached?.Contains(part.ComponentId)==true)continue;
            if(part.HeldItemId is { } id)ids.Add(id);
            foreach(var worn in part.WornItems)ids.Add(worn.ItemId);
        }
        foreach(var id in ids.OrderBy(id=>id.Value))
            if(_itemStorage.GetItem(id) is { } item&&item.PhysicalLifecycleState!=LifecycleState.Destroyed)
                foreach(var part in item.Parts.Values.OrderBy(p=>p.PartId.Value))
                    if(part.Compartment is { } compartment)yield return (item,compartment);
    }

    private bool TryMeasure(ItemInstance item,out double volume,out double weight,out HashSet<EntityId> descendants)
    {
        var seen=new HashSet<EntityId>();
        var (rootVolume,_)=ComputeItemVolumeAndWeight(item);
        double total=0;
        bool Visit(ItemInstance current,int depth)
        {
            if(depth>9||!seen.Add(current.ItemId))return false;
            var (v,w)=ComputeItemVolumeAndWeight(current);
            if(!double.IsFinite(v)||v<0||!double.IsFinite(w)||w<0)return false;
            total+=w;
            foreach(var id in current.Parts.Values.Where(p=>p.Compartment is not null).SelectMany(p=>p.Compartment!.Contents))
                if(_itemStorage.GetItem(id) is not { } child||!Visit(child,depth+1))return false;
            return double.IsFinite(total);
        }
        var success=Visit(item,0);
        volume=rootVolume;weight=total;descendants=seen;
        return success;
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
    private (double VolumeLitres, double WeightKg) ComputeItemVolumeAndWeight(ItemInstance item)
    {
        double totalVolume = 0.0;
        double totalWeight = 0.0;

        foreach (var (_, part) in item.Parts)
        {
            // PhysicalBase.Volume is in m³; convert to litres (1 m³ = 1000 L)
            totalVolume += part.Volume * 1000.0;
            totalWeight += part.HasDensityResolver || _density is null ? part.Mass : part.Volume * _density(part.MaterialId);
        }

        return (totalVolume, totalWeight);
    }


}
