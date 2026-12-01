using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Containers;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Monsters;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.Combat;

public static class PhysicalCombatDrops
{
    public static void PlaceSeverance(CelestialBodyState body,PhysicalMeleeContact hit,
        SeveranceReport report,int size,double gameSeconds,ItemStorageService items,Func<DefinitionId,double>? density=null,
        PhysicalRigSnapshot? beforeCut=null,WorldVolumeQueries? world=null)
    {
        if(report.PhysicalConsequencesApplied||report.CreatedPlacedObject is not { } limb||
            !hit.Position.IsValid||size<=0||body.PlacedObjects.Any(o=>o.ObjectId==limb.ObjectId))return;
        var part=report.SeveredPart;
        if(!part.IsSevered||!hit.Creature.BodyParts.Contains(part))return;
        var mass=part.HasDensityResolver||density is null?part.Mass:part.Volume*density(part.MaterialId);
        if(!double.IsFinite(mass)||mass<0||mass>float.MaxValue)return;
        limb.Mass=(float)mass;
        limb.PhysicalPosition=hit.Position;
        limb.PhysicalWidth=part.Width;limb.PhysicalHeight=part.Height;limb.PhysicalDepth=part.Depth;
        limb.MaterialId=part.MaterialId;limb.PartType=part.PartType.ToString();
        limb.GameSecondsCreated=gameSeconds;
        limb.DetachedAnatomy=DetachedAnatomyShape.Capture(hit.Creature,part,beforeCut);
        if(world is not null&&limb.DetachedAnatomy is { } anatomy&&
            PhysicalDetachedPlacement.TryFind(world,body,hit.Position,anatomy,out var anchor))
            limb.PhysicalPosition=anchor;
        // If clearance is unavailable, preserve the unique severance object at
        // the original hit instead of deleting loot. The session reports it.
        body.PlacedObjects.Add(limb);
        report.PhysicalConsequencesApplied=true;
        // Use the same anatomical parent mapping as physical contact and presentation.
        // Descendants of a severed joint disappear from the rig, so they cannot retain a grip.
        var layout=CreatureRigLayout.Build(hit.Creature.BodyParts);
        var detached=layout.GetDetachedPartIds();

        PhysicalEquipmentDrops.PlaceSeveredEquipment(body,hit,report,detached,size,gameSeconds,items,density);
        var released=new HashSet<EntityId>();
        foreach(var joint in layout.Parts)
        {
            if(!detached.Contains(joint.Part.ComponentId)||joint.Part.HeldItemId is not { } held)continue;
            joint.Part.HeldItemId=null;
            released.Add(held);
        }

        foreach(var held in released.OrderBy(id=>id.Value))
        {
            // A second functioning hand may still hold the same item.
            if(hit.Creature.BodyParts.Any(p=>!p.IsSevered&&!detached.Contains(p.ComponentId)&&p.HeldItemId==held))continue;
            if(hit.Creature.HeldBodyParts.ContainsKey(held))
            {
                if(!body.PlacedObjects.Any(o=>o.ObjectId==held.Value)&&
                    hit.Creature.TryTakeHeldBodyPart(held,out var carriedLimb)&&carriedLimb is not null)
                    body.PlacedObjects.Add(carriedLimb.ToPlaced(hit.Position));
                continue;
            }
            PhysicalEquipmentDrops.DropItemTree(body,hit.Creature,held,hit.Position,size,items);
        }
    }

    public static int PlaceDetachedParts(CelestialBodyState body,SpatialCoordinate origin,
        MiningSwingResult result,ItemStorageService items,double gameSeconds,Func<DefinitionId,double>? density=null,
        PlacedLocationContext location=PlacedLocationContext.Dungeon)
    {
        if(!origin.IsValid||!result.Succeeded||result.PhysicalDropsApplied)return 0;
        result.PhysicalDropsApplied=true;
        var retained=0;
        var owner=result.UpdatedWielder as CreatureEntity;
        var containers=new ContainerService(items,density);
        foreach(var snapshot in result.DetachedPartSnapshots.DistinctBy(s=>s.PartId))
        {
            if(result.UpdatedWeapon.Parts.ContainsKey(snapshot.PartId))continue;
            var part=snapshot.Part;
            var item=new ItemInstance(result.UpdatedWeapon.SchemaVersion,result.UpdatedWeapon.DefinitionVersion,
                EntityId.New(),snapshot.PartId){Name="Detached weapon part",LifecycleState=ItemLifecycleState.Finalized};
            item.Parts.Add(snapshot.PartId,part);
            if(!containers.TryGetIndependentTree(item,out var tree)||!containers.TryGetItemLoad(item,out _,out var mass)||
                tree.Any(e=>e.OwnerCharacterId.HasValue&&e.OwnerCharacterId!=owner?.Id)||
                tree.Any(e=>body.DroppedItems.Any(d=>d.ItemId==e.ItemId)||body.PlacedObjects.Any(o=>o.LinkedItemId==e.ItemId)))
            {
                // Preserve a malformed detached component and its links for recovery, rather than losing its payload.
                item.OwnerCharacterId=owner?.Id;
                owner?.AddOwnedItem(item.ItemId);
                items.StoreItem(item);retained++;continue;
            }
            foreach(var entry in tree)
            {
                owner?.RemoveOwnedItem(entry.ItemId);
                if(owner is not null)
                {
                    while(owner.TryReleaseItem(entry.ItemId)) { }
                    foreach(var bp in owner.BodyParts)bp.WornItems.RemoveAll(w=>w.ItemId==entry.ItemId);
                }
                entry.OwnerCharacterId=null;entry.WorldPresence=null;
            }
            items.StoreItems(tree);
            body.PlacedObjects.Add(new PlacedObject{ObjectId=item.ItemId.Value,Category=PlacedObjectCategory.Item,
                Location=location,PhysicalPosition=origin,LinkedItemId=item.ItemId,
                DisplayName=item.Name,Mass=(float)mass,MaterialId=part.MaterialId,
                PhysicalWidth=part.Width,PhysicalHeight=part.Height,PhysicalDepth=part.Depth,GameSecondsCreated=gameSeconds});
        }
        return retained;
    }
}
