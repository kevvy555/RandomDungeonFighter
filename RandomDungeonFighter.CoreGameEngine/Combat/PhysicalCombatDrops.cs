using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Monsters;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.Combat;

public static class PhysicalCombatDrops
{
    public static void PlaceSeverance(CelestialBodyState body,PhysicalMeleeContact hit,
        SeveranceReport report,int size,double gameSeconds,ItemStorageService items,Func<DefinitionId,double>? density=null)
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

    public static void PlaceDetachedParts(CelestialBodyState body,SpatialCoordinate origin,
        MiningSwingResult result,ItemStorageService items,double gameSeconds)
    {
        if(!origin.IsValid||!result.Succeeded)return;
        foreach(var snapshot in result.DetachedPartSnapshots.DistinctBy(s=>s.PartId))
        {
            if(result.UpdatedWeapon.Parts.ContainsKey(snapshot.PartId)||body.PlacedObjects.Any(o=>o.ObjectId==snapshot.PartId.Value))continue;
            var part=snapshot.Part;
            var item=new ItemInstance(result.UpdatedWeapon.SchemaVersion,result.UpdatedWeapon.DefinitionVersion,
                snapshot.PartId,snapshot.PartId){Name="Detached weapon part",LifecycleState=ItemLifecycleState.Finalized};
            if(items.GetItem(item.ItemId) is not null)continue;
            item.Parts.Add(snapshot.PartId,part);
            items.StoreItem(item);
            body.PlacedObjects.Add(new PlacedObject{ObjectId=snapshot.PartId.Value,Category=PlacedObjectCategory.Item,
                Location=PlacedLocationContext.Dungeon,PhysicalPosition=origin,LinkedItemId=item.ItemId,
                DisplayName=item.Name,Mass=(float)part.Mass,MaterialId=part.MaterialId,
                PhysicalWidth=part.Width,PhysicalHeight=part.Height,PhysicalDepth=part.Depth,GameSecondsCreated=gameSeconds});
        }
    }
}
