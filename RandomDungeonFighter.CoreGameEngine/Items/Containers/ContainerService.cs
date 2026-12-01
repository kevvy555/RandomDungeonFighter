using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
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
    private readonly IDefinitionStore? _definitions;

    public ContainerService(ItemStorageService itemStorage, Func<DefinitionId,double>? density = null, IDefinitionStore? definitions = null)
    {
        _itemStorage = itemStorage ?? throw new ArgumentNullException(nameof(itemStorage));
        _density = density;
        _definitions = definitions;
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

    public bool TryStoreInCarriedCompartment(CreatureEntity creature, ItemInstance item,bool persist=true)
    {
        var carried=CarriedCompartments(creature).Where(x=>persist||
            TryGetIndependentTree(x.Item,out var tree)&&tree.All(e=>e.OwnerCharacterId==creature.Id&&creature.OwnsItem(e.ItemId))).ToArray();
        if (FindCarriedContainerPath(creature,item.ItemId) is not null) return true;
        if (!TryMeasure(item,out var volume,out var weight,out var descendants,9)) return false;
        var target=carried.Where(x=>x.Item.ItemId!=item.ItemId&&!descendants.Contains(x.Item.ItemId)&&
                HasCapacity(x.Compartment,volume,weight))
            .OrderByDescending(x=>x.Compartment.MaxVolume-x.Compartment.CurrentVolume)
            .FirstOrDefault();
        if(target.Compartment is null)return false;
        target.Compartment.Contents.Add(item.ItemId);
        target.Compartment.CurrentVolume+=volume;
        target.Compartment.CurrentWeight+=weight;
        if(persist)_itemStorage.StoreItems(new[]{target.Item,item});
        return true;
    }

    private static bool HasCapacity(Compartment compartment,double volume,double weight) =>
        double.IsFinite(compartment.MaxVolume)&&double.IsFinite(compartment.MaxWeight)&&
        double.IsFinite(compartment.CurrentVolume)&&double.IsFinite(compartment.CurrentWeight)&&
        compartment.CurrentVolume>=0&&compartment.CurrentWeight>=0&&
        compartment.MaxVolume-compartment.CurrentVolume>=volume-1e-9&&
        compartment.MaxWeight-compartment.CurrentWeight>=weight-1e-9;

    /// <summary>Remove a carried-compartment reference without deleting the item instance.
    /// A nested removal reduces the weight of every containing compartment.</summary>
    public bool TryDetachFromCarriedCompartment(CreatureEntity creature,ItemInstance item)
    {
        var path=FindCarriedContainerPath(creature,item.ItemId);
        if(path is null||!TryMeasure(item,out var volume,out var weight,out _))return false;
        var parent=path[^1].Compartment;
        parent.Contents.Remove(item.ItemId);
        parent.CurrentVolume=Math.Max(0,parent.CurrentVolume-volume);
        foreach(var entry in path)
            entry.Compartment.CurrentWeight=Math.Max(0,entry.Compartment.CurrentWeight-weight);
        _itemStorage.StoreItems(path.Select(x=>x.Item).DistinctBy(x=>x.ItemId));
        return true;
    }

    /// <summary>Detach an owned nested item, or succeed if it is not contained anywhere.
    /// Reject inaccessible or inconsistent references before equipment state is changed.</summary>
    public bool TryExtractForEquipment(CreatureEntity creature,ItemInstance item)
    {
        var parents=_itemStorage.GetAll().Where(i=>i.Parts.Values.Any(p=>p.Compartment?.Contents.Contains(item.ItemId)==true)).ToArray();
        if(parents.Length==0)return TryGetIndependentTree(item,out _);
        if(parents.Length!=1||parents[0].OwnerCharacterId!=creature.Id||
            parents[0].Parts.Values.Sum(p=>p.Compartment?.Contents.Count(id=>id==item.ItemId)??0)!=1)return false;
        var path=FindCarriedContainerPath(creature,item.ItemId);
        if(path is null||path.Any(e=>e.Item.OwnerCharacterId!=creature.Id)||
            path[^1].Item.ItemId!=parents[0].ItemId||
            path[^1].Compartment.Contents.Count(id=>id==item.ItemId)!=1||
            !TryGetIndependentTree(item,out _,path[^1].Compartment))return false;
        return TryDetachFromCarriedCompartment(creature,item);
    }

    private List<(ItemInstance Item,Compartment Compartment)>? FindCarriedContainerPath(CreatureEntity creature,EntityId target)
    {
        foreach(var root in CarriedCompartments(creature).Select(x=>x.Item).DistinctBy(x=>x.ItemId))
        {
            if(root.ItemId==target||!TryGetItemTree(root,out _))continue;
            var path=new List<(ItemInstance,Compartment)>();
            bool Search(ItemInstance current)
            {
                foreach(var compartment in current.Parts.Values.OrderBy(p=>p.PartId.Value).Select(p=>p.Compartment).OfType<Compartment>())
                {
                    path.Add((current,compartment));
                    if(compartment.Contents.Contains(target))return true;
                    foreach(var id in compartment.Contents)
                        if(_itemStorage.GetItem(id) is { } child&&Search(child))return true;
                    path.RemoveAt(path.Count-1);
                }
                return false;
            }
            if(Search(root))return path;
        }
        return null;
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
        var roots=new List<ItemInstance>();
        var nested=new HashSet<EntityId>();
        foreach(var id in ids.OrderBy(id=>id.Value))
            if(_itemStorage.GetItem(id) is { } item&&item.PhysicalLifecycleState!=LifecycleState.Destroyed&&
                TryGetItemTree(item,out var tree))
            {
                roots.Add(item);
                foreach(var child in tree.Skip(1))nested.Add(child.ItemId);
            }
        foreach(var item in roots.Where(i=>!nested.Contains(i.ItemId)))
            foreach(var part in item.Parts.Values.OrderBy(p=>p.PartId.Value))
                if(part.Compartment is { } compartment)yield return (item,compartment);
    }

    /// <summary>Resolve one valid, bounded containment tree, rejecting missing and duplicate IDs or cycles.</summary>
    public bool TryGetItemTree(ItemInstance item,out IReadOnlyList<ItemInstance> tree,int maxDepth=10)
    {
        var seen=new HashSet<EntityId>();
        var resolved=new List<ItemInstance>();
        bool Visit(ItemInstance current,int depth)
        {
            if(depth>maxDepth||!seen.Add(current.ItemId))return false;
            resolved.Add(current);
            foreach(var id in current.Parts.Values.Where(p=>p.Compartment is not null).SelectMany(p=>p.Compartment!.Contents))
                if(_itemStorage.GetItem(id) is not { } child||!Visit(child,depth+1))return false;
            return true;
        }
        var valid=maxDepth is >=0 and <=10&&Visit(item,0);
        tree=valid?resolved:Array.Empty<ItemInstance>();
        return valid;
    }

    /// <summary>Resolve a transferable root: no external parent may reference any member.
    /// This catches duplicated world proxies and shared children across independent trees.</summary>
    public bool TryGetIndependentTree(ItemInstance item,out IReadOnlyList<ItemInstance> tree,Compartment? releasingFrom=null)
    {
        if(!TryGetItemTree(item,out tree))return false;
        var ids=tree.Select(i=>i.ItemId).ToHashSet();
        if(_itemStorage.GetAll().Any(parent=>!ids.Contains(parent.ItemId)&&
            parent.Parts.Values.Any(p=>p.Compartment is { } compartment&&compartment!=releasingFrom&&compartment.Contents.Any(ids.Contains))))
        {tree=Array.Empty<ItemInstance>();return false;}
        return true;
    }

    public bool TryGetItemLoad(ItemInstance item,out double volume,out double weight) =>
        TryMeasure(item,out volume,out weight,out _);

    private bool TryMeasure(ItemInstance item,out double volume,out double weight,out HashSet<EntityId> descendants,int maxDepth=10)
    {
        var (rootVolume,_)=ComputeItemVolumeAndWeight(item);
        volume=rootVolume;weight=0;descendants=new();
        if(!TryGetItemTree(item,out var tree,maxDepth))return false;
        foreach(var current in tree)
        {
            var (v,w)=ComputeItemVolumeAndWeight(current);
            if(!double.IsFinite(v)||v<0||!double.IsFinite(w)||w<0)return false;
            weight+=w;descendants.Add(current.ItemId);
        }
        return double.IsFinite(weight);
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
            if(!double.IsFinite(part.Volume)||part.Width<0||part.Height<0||part.Depth<0)
                return (double.NaN,double.NaN);
            if(_definitions is not null && PhysicalItemMeasurements.TryGetScale(part,_definitions,out var scale))
            {
                totalVolume += PhysicalItemMeasurements.Volume(part,scale)*1000;
                totalWeight += PhysicalItemMeasurements.Mass(part,scale,_definitions.GetMaterial(part.MaterialId));
                continue;
            }
            totalVolume += part.Volume * 1000.0;
            totalWeight += part.HasDensityResolver || _density is null ? part.Mass : part.Volume * _density(part.MaterialId);
        }

        return (totalVolume, totalWeight);
    }


}
