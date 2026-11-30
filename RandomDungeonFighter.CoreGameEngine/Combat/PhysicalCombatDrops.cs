using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Monsters;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.Combat;

internal static class PhysicalCombatDrops
{
    public static void PlaceSeverance(CelestialBodyState body,PhysicalMeleeContact hit,
        SeveranceReport report,int size,double gameSeconds)
    {
        if(report.CreatedPlacedObject is not { } limb)return;
        var part=report.SeveredPart;
        limb.PhysicalPosition=hit.Position;
        limb.PhysicalWidth=part.Width;limb.PhysicalHeight=part.Height;limb.PhysicalDepth=part.Depth;
        limb.MaterialId=part.MaterialId;limb.PartType=part.PartType.ToString();
        limb.GameSecondsCreated=gameSeconds;
        body.PlacedObjects.Add(limb);
        if(part.HeldItemId is { } held)
        {
            part.HeldItemId=null;
            hit.Creature.RemoveOwnedItem(held);
            var drop=new Monsters.DroppedItemEntity{ItemId=held,SourceSpeciesId=hit.Creature.SpeciesId};
            var m=hit.Creature as MonsterInstance;
            drop.SetPhysicalLocation(hit.Position,m?.DepthLevel??0,m?.DungeonIndex??0,size);
            body.DroppedItems.Add(drop);
        }
    }

    public static void PlaceDetachedParts(CelestialBodyState body,SpatialCoordinate origin,
        MiningSwingResult result,ItemStorageService items,double gameSeconds)
    {
        foreach(var snapshot in result.DetachedPartSnapshots)
        {
            var part=snapshot.Part;
            var item=new ItemInstance(result.UpdatedWeapon.SchemaVersion,result.UpdatedWeapon.DefinitionVersion,
                EntityId.New(),snapshot.PartId){Name="Detached weapon part",LifecycleState=ItemLifecycleState.Finalized};
            item.Parts.Add(snapshot.PartId,part);
            items.StoreItem(item);
            body.PlacedObjects.Add(new PlacedObject{ObjectId=Guid.NewGuid(),Category=PlacedObjectCategory.Item,
                Location=PlacedLocationContext.Dungeon,PhysicalPosition=origin,LinkedItemId=item.ItemId,
                DisplayName=item.Name,Mass=(float)part.Mass,MaterialId=part.MaterialId,
                PhysicalWidth=part.Width,PhysicalHeight=part.Height,PhysicalDepth=part.Depth,GameSecondsCreated=gameSeconds});
        }
    }
}
