using RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;
using RandomDungeonFighter.CoreGameEngine.Items;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Containers;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Monsters;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.Combat;

/// <summary>Applies existing armour-break/severance results to authoritative equipment and physical objects.</summary>
public static class PhysicalEquipmentDrops
{
    public static void ApplyArmourDamage(CelestialBodyState body,PhysicalMeleeContact hit,
        IEnumerable<EntityId> wornBefore,IEnumerable<ArmourBreakEntry> breaks,double gameSeconds,
        ItemStorageService items,Func<DefinitionId,double> density)
    {
        var ids=wornBefore.Distinct().ToArray();
        var affected=ids.Select(items.GetItem).OfType<ItemInstance>().ToArray();
        foreach(var entry in breaks.DistinctBy(e=>e.BrokenPartId))
        {
            var item=affected.FirstOrDefault(i=>i.Parts.ContainsKey(entry.BrokenPartId)&&
                (entry.ArmourItemId.Value==Guid.Empty||entry.ArmourItemId==i.ItemId));
            if(item is not null)
                BreakPart(body,hit,item,entry.BrokenPartId,gameSeconds,items,density);
        }
        // Coverage durability is mutated by the existing armour resolver even when no break occurs.
        if(affected.Length>0)items.StoreItems(affected);
    }

    public static void PlaceSeveredEquipment(CelestialBodyState body,PhysicalMeleeContact hit,
        SeveranceReport report,IReadOnlySet<EntityId> detached,int size,double gameSeconds,
        ItemStorageService items,Func<DefinitionId,double>? density=null)
    {
        var creature=hit.Creature;
        var worn=report.DetachedWornItems.Concat(creature.BodyParts.Where(p=>detached.Contains(p.ComponentId))
            .SelectMany(p=>p.WornItems)).DistinctBy(w=>(w.ItemId,w.ItemPartId)).ToArray();
        foreach(var part in creature.BodyParts.Where(p=>detached.Contains(p.ComponentId)))
            part.WornItems.Clear();
        foreach(var group in worn.GroupBy(w=>w.ItemId))
        {
            if(items.GetItem(group.Key) is not { } item)continue;
            foreach(var entry in group)
            {
                // Coverage identifies actual armour; a material category alone does not make a ring armour.
                if(item.ArmourCoverage?.Any(c=>c.ItemPartId==entry.ItemPartId)==true)
                    BreakPart(body,hit,item,entry.ItemPartId,gameSeconds,items,density);
            }
            if(item.PhysicalLifecycleState!=LifecycleState.Destroyed&&
                !creature.BodyParts.Any(p=>p.WornItems.Any(w=>w.ItemId==item.ItemId)||p.HeldItemId==item.ItemId))
                DropItemTree(body,creature,item.ItemId,hit.Position,size,items);
        }
    }

    private static void BreakPart(CelestialBodyState body,PhysicalMeleeContact hit,ItemInstance item,
        EntityId partId,double gameSeconds,ItemStorageService items,Func<DefinitionId,double>? density)
    {
        if(!item.Parts.TryGetValue(partId,out var part)||part.Durability.Current01<=0)return;
        var creature=hit.Creature;
        // A broken container component ejects its actual contents rather than deleting their item records.
        if(part.Compartment is { } compartment)
        {
            var trees=new ContainerService(items);
            var seen=new HashSet<EntityId>{item.ItemId};
            foreach(var id in compartment.Contents)
                if(items.GetItem(id) is not { } child||!trees.TryGetItemTree(child,out var tree)||
                    tree.Any(e=>!seen.Add(e.ItemId)))return;
            foreach(var id in compartment.Contents.ToArray())
                DropItemTree(body,creature,id,hit.Position,1,items,createPlaced:true,gameSeconds:gameSeconds);
            compartment.Contents.Clear();
            compartment.CurrentVolume=compartment.CurrentWeight=0;
        }
        var mass=part.HasDensityResolver||density is null?part.Mass:part.Volume*density(part.MaterialId);
        part.Durability=new DurabilityState(0);
        if(item.ArmourCoverage is { } coverage)
            foreach(var c in coverage.Where(c=>c.ItemPartId==partId))c.Durability=0;
        foreach(var bp in creature.BodyParts)
            bp.WornItems.RemoveAll(w=>w.ItemId==item.ItemId&&w.ItemPartId==partId);
        // Stable component identity plus the durability transition prevents duplicate scrap.
        if(double.IsFinite(mass)&&mass>0&&!body.PlacedObjects.Any(o=>o.ObjectId==partId.Value))
        {
            body.PlacedObjects.Add(new PlacedObject
            {
                ObjectId=partId.Value,Category=PlacedObjectCategory.Debris,Location=PlacedLocationContext.Dungeon,
                PhysicalPosition=hit.Position,MaterialId=part.MaterialId,Mass=(float)(mass*.5),
                PhysicalWidth=part.Width,PhysicalHeight=part.Height*.5,PhysicalDepth=part.Depth,
                DisplayName="Armour scrap",IsScrap=true,GameSecondsCreated=gameSeconds,
                PhysicalLifecycleState=LifecycleState.Destroyed
            });
        }
        item.PhysicalLifecycleState=item.Parts.Values.All(p=>p.Durability.Current01<=0)
            ?LifecycleState.Destroyed:LifecycleState.Damaged;
        if(item.PhysicalLifecycleState==LifecycleState.Destroyed)
        {
            creature.RemoveOwnedItem(item.ItemId);
            while(creature.TryReleaseItem(item.ItemId)) { }
            foreach(var bp in creature.BodyParts)bp.WornItems.RemoveAll(w=>w.ItemId==item.ItemId);
            item.OwnerCharacterId=null;item.WorldPresence=null;
        }
        items.StoreItem(item);
    }

    /// <summary>Release an intact item tree at a physical position, preserving all nested IDs.</summary>
    public static bool DropItemTree(CelestialBodyState body,CreatureEntity creature,EntityId id,
        SpatialCoordinate position,int size,ItemStorageService items,bool createPlaced=false,double gameSeconds=0)
    {
        if(!position.IsValid||items.GetItem(id) is not { } item||
            !new ContainerService(items).TryGetItemTree(item,out var tree))return false;
        if(tree.Any(e=>e.OwnerCharacterId is { } owner&&owner!=creature.Id))return false;
        if(body.DroppedItems.Any(d=>d.ItemId==id)||body.PlacedObjects.Any(o=>o.LinkedItemId==id))return false;
        if(createPlaced&&!item.Parts.ContainsKey(item.RootPartId))return false;
        foreach(var entry in tree)
        {
            creature.RemoveOwnedItem(entry.ItemId);
            while(creature.TryReleaseItem(entry.ItemId)) { }
            foreach(var bp in creature.BodyParts)bp.WornItems.RemoveAll(w=>w.ItemId==entry.ItemId);
            entry.OwnerCharacterId=null;entry.WorldPresence=null;
        }
        items.StoreItems(tree);
        if(createPlaced)
        {
            var root=item.Parts[item.RootPartId];
            body.PlacedObjects.Add(new PlacedObject
            {
                ObjectId=id.Value,LinkedItemId=id,Category=PlacedObjectCategory.Item,
                Location=PlacedLocationContext.Dungeon,PhysicalPosition=position,
                MaterialId=root.MaterialId,PhysicalWidth=root.Width,PhysicalHeight=root.Height,
                PhysicalDepth=root.Depth,Mass=(float)tree.Sum(e=>e.Parts.Values.Sum(p=>p.Mass)),
                DisplayName=item.Name,GameSecondsCreated=gameSeconds,PhysicalLifecycleState=item.PhysicalLifecycleState
            });
        }
        else
        {
            var monster=creature as MonsterInstance;
            var drop=new DroppedItemEntity{ItemId=id,SourceSpeciesId=creature.SpeciesId};
            drop.SetPhysicalLocation(position,monster?.DepthLevel??0,monster?.DungeonIndex??0,size);
            body.DroppedItems.Add(drop);
        }
        return true;
    }
}
