using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Doors;
using RandomDungeonFighter.CoreGameEngine.Sound;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Containers;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Monsters;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

/// <summary>Canonical proximity and occlusion checks before committing existing pickup/door operations.</summary>
public sealed class PhysicalWorldInteraction(CharacterService characters,IDefinitionStore? definitions=null,
    DeferredContentGeneratorRegistry? deferred=null)
{
    private const float Reach=1.5f;
    private const float DoorReach=1.8f;
    private sealed record Target(Guid Id,SpatialCoordinate Position,float Radius,Func<string> Interact,PhysicalObjectBox? Box=null);
    private readonly PlacedPickupService _pickup = new(characters.ItemStorage);
    private readonly PlacedExamineService? _examine=definitions is null?null:new(definitions,deferred??new DeferredContentGeneratorRegistry());

    public string Interact(GameSessionController controller,Vector3 direction,Action<PhysicalSoundCue>? sound=null)
    {
        var player=characters.GetCurrentCharacter();
        var body=controller.CurrentDigState;
        var view=controller.GetPhysicalPlayerView();
        if(!controller.IsPlaying||view.Context is not (PhysicalMovementContext.Surface or PhysicalMovementContext.Underground)||player is null||player.IsDead||body is null||!float.IsFinite(direction.LengthSquared())||
            direction.LengthSquared()<.00001f)return string.Empty;
        direction=Vector3.Normalize(direction);
        var world=new WorldVolumeQueries(controller.Session.Config.SegmentSizeTiles,controller.Session.CreateVolume);
        var door=PhysicalSight.FirstDoor(world,body.Doors,view.Position,direction,DoorReach);
        var wall=VoxelRaycast.FirstSolid(world,view.Position,direction,DoorReach);
        var doorLimit=Math.Min(DoorReach,wall?.Distance??DoorReach);
        var limit=Math.Min(Reach,doorLimit);
        if(door is { } d)limit=Math.Min(limit,d.Distance);
        Target? best=null;
        var nearest=(float)limit;
        var targets=Targets(body,world.SegmentSize,controller.AnatomyCalibration).GroupBy(t=>t.Id).OrderBy(g=>g.Key);
        foreach(var group in targets)
        {
            if(group.Key==Guid.Empty||group.Count()!=1)continue;
            var target=group.Single();
            if(!TryTarget(world,body,view.Position,direction,target,nearest,out var distance))continue;
            if(best is not null&&distance>=nearest)continue;
            nearest=distance;best=target;
        }
        if(best is not null)return best.Interact();
        if(door is { } panel&&panel.Distance<=doorLimit&&!PhysicalCorpseStacks.BlocksRay(body,view.Position,
            SpatialCoordinateMath.Translate(view.Position,world.SegmentSize,direction.X*panel.Distance,direction.Y*panel.Distance,direction.Z*panel.Distance),world.SegmentSize))
        {
            var leaf=panel.Door;
            if(leaf.IsLocked)
            {
                if(leaf.LinkedKeyId is not { } key||!player.OwnsItem(key)||characters.GetItem(key) is null)
                    return "Locked - key required";
                if(!body.Doors.UnlockDoor(leaf.DoorId,key,()=>characters.TryDeleteInventoryObject(key)))
                    return "Cannot consume key - check inventory ownership";
                return "Door unlocked";
            }
            if(leaf.State==Doors.DoorState.Open)
            {body.Doors.CloseDoor(leaf.DoorId);sound?.Invoke(new(GameSoundId.DoorClose));return "Door closing";}
            if(leaf.State!=Doors.DoorState.Opening&&leaf.IsTwoWaySwing&&leaf.CurrentAngleDegrees<.5f)
                body.Doors.SetPhysicalSwingSide(leaf,Doors.DoorSwingCalculator.IsPlayerOnFaceSide(leaf,view.Position,world.SegmentSize)
                    ?Doors.DoorSwingDirection.Left:Doors.DoorSwingDirection.Right);
            body.Doors.OpenDoor(leaf.DoorId);sound?.Invoke(new(GameSoundId.DoorOpen));return "Door opening";
        }
        return "Nothing within reach";
    }

    public (bool Success,string Message) DropInventoryObject(GameSessionController controller,EntityId id,double gameSeconds)
    {
        var player=characters.GetCurrentCharacter();
        if(!controller.IsPlaying||player is null||player.IsDead||!player.OwnsItem(id))return (false,"Object is not carried");
        if(player.HeldBodyParts.ContainsKey(id))return DropHeldBodyPart(controller,id);
        var body=controller.CurrentDigState;
        var view=controller.GetPhysicalPlayerView();
        if(body is null||view.BodyId is null||
            view.Context is not (PhysicalMovementContext.Surface or PhysicalMovementContext.Underground))
            return (false,"No physical location for dropping an item");
        var world=new WorldVolumeQueries(controller.Session.Config.SegmentSizeTiles,controller.Session.CreateVolume);
        var direction=new Vector3(MathF.Sin(view.FacingAngle),-MathF.Cos(view.FacingAngle),0);
        if(player.GetResourceChunk(id) is { IsActive:true } chunk)
        {
            if(body.ResourceChunks.Any(c=>c.Id==id))return (false,"Resource already exists in world");
            if(!TryFindDropPosition(world,body,view.Position,direction,chunk.Width,chunk.Height,chunk.Depth,out var position))
                return (false,"No clear space to drop resource");
            if(!player.RemoveResourceChunk(id))return (false,"Resource is no longer carried");
            chunk.Position=position;
            body.ResourceChunks.Add(chunk);
            return (true,"Dropped resource");
        }
        if(characters.GetItem(id) is not { } item||!item.Parts.TryGetValue(item.RootPartId,out var root))
            return (false,"Item geometry unavailable");
        if(body.DroppedItems.Any(d=>d.ItemId==id)||body.PlacedObjects.Any(o=>o.LinkedItemId==id||o.ObjectId==id.Value))
            return (false,"Item already exists in world");
        if(!characters.TryGetItemLoad(item,out _,out var itemMass)||itemMass>float.MaxValue)return (false,"Invalid item contents or mass");
        if(!TryFindDropPosition(world,body,view.Position,direction,root.Width,root.Height,root.Depth,out var itemPosition))
            return (false,"No clear space to drop item");
        if(!characters.TryReleaseItemForDrop(id))
            return (false,"Unequip the item or resolve invalid container ownership before dropping");
        body.PlacedObjects.Add(new PlacedObject
        {
            ObjectId=id.Value,LinkedItemId=id,Category=PlacedObjectCategory.Item,
            Location=view.Context==PhysicalMovementContext.Surface?PlacedLocationContext.Surface:PlacedLocationContext.Dungeon,
            PhysicalPosition=itemPosition,PhysicalWidth=root.Width,PhysicalHeight=root.Height,PhysicalDepth=root.Depth,
            MaterialId=root.MaterialId,Mass=(float)itemMass,DisplayName=item.Name,
            PhysicalLifecycleState=item.PhysicalLifecycleState,IsScrap=item.IsScrap,GameSecondsCreated=gameSeconds
        });
        return (true,"Dropped "+item.Name);
    }

    public (bool Success,string Message) DropHeldBodyPart(GameSessionController controller,EntityId id)
    {
        var player=characters.GetCurrentCharacter();
        var body=controller.CurrentDigState;
        var view=controller.GetPhysicalPlayerView();
        if(!controller.IsPlaying||player is null||player.IsDead||body is null||view.BodyId is null||
            view.Context is not (PhysicalMovementContext.Surface or PhysicalMovementContext.Underground))
            return (false,"No physical location for dropping an item");
        if(!player.HeldBodyParts.TryGetValue(id,out var limb))return (false,"Limb is no longer carried");
        var world=new WorldVolumeQueries(controller.Session.Config.SegmentSizeTiles,controller.Session.CreateVolume);
        var direction=new Vector3(MathF.Sin(view.FacingAngle),-MathF.Cos(view.FacingAngle),0);
        var location=view.Context==PhysicalMovementContext.Surface?PlacedLocationContext.Surface:PlacedLocationContext.Dungeon;
        var extent=PhysicalObjectBox.FromPlaced(limb.ToPlaced()).Size;
        if(!TryFindDropPosition(world,body,view.Position,direction,extent,out var position))
            return (false,"No clear space to drop limb");
        if(body.PlacedObjects.Any(o=>o.ObjectId==id.Value))return (false,"Limb already exists in world");
        if(!player.TryTakeHeldBodyPart(id,out _))return (false,"Limb is no longer carried");
        body.PlacedObjects.Add(limb.ToPlaced(position,location));
        return (true,"Dropped "+limb.DisplayName);
    }

    public static bool TryFindDropPosition(WorldVolumeQueries world,CelestialBodyState body,
        SpatialCoordinate origin,Vector3 direction,double width,double height,double depth,out SpatialCoordinate position)
    {
        position=SpatialCoordinate.None;
        if(!origin.IsValid||!double.IsFinite(width)||!double.IsFinite(height)||!double.IsFinite(depth)||width<=0||height<=0||depth<=0||!float.IsFinite(direction.LengthSquared())||direction.LengthSquared()<.00001f)return false;
        return TryFindDropPosition(world,body,origin,direction,PhysicalObjectBox.FromDimensions(origin,width,height,depth).Size,out position);
    }

    private static bool TryFindDropPosition(WorldVolumeQueries world,CelestialBodyState body,
        SpatialCoordinate origin,Vector3 direction,Vector3 extent,out SpatialCoordinate position)
    {
        position=SpatialCoordinate.None;
        if(!origin.IsValid||!float.IsFinite(extent.LengthSquared())||extent.X<=0||extent.Y<=0||extent.Z<=0||
            !float.IsFinite(direction.LengthSquared())||direction.LengthSquared()<.00001f)return false;
        direction=Vector3.Normalize(direction);
        foreach(var distance in new[]{.75f,.5f,0f})
        {
            var candidate=SpatialCoordinateMath.Translate(origin,world.SegmentSize,direction.X*distance,direction.Y*distance,direction.Z*distance);
            var min=SpatialCoordinateMath.Translate(candidate,world.SegmentSize,-extent.X/2,-extent.Y/2,-extent.Z/2);
            if(!world.HasClearance(min,extent.X,extent.Y,extent.Z)||
                !PhysicalSight.IsClear(world,body.Doors,origin,candidate)||
                PhysicalCorpseStacks.BlocksRay(body,origin,candidate,world.SegmentSize)||
                PhysicalDoorCollision.IsBlocked(body.Doors,candidate,Math.Max(extent.X,Math.Max(extent.Y,extent.Z))/2,world.SegmentSize))continue;
            position=candidate;return true;
        }
        return false;
    }

    private static bool TryTarget(WorldVolumeQueries world,CelestialBodyState body,SpatialCoordinate origin,
        Vector3 direction,Target target,float reach,out float distance)
    {
        if(target.Box is not { } box)
            return TryContact(world,body,origin,direction,target.Position,target.Radius,reach,out distance);
        if(!box.TryHit(origin,direction,reach,world.SegmentSize,out distance))return false;
        var contact=SpatialCoordinateMath.Translate(origin,world.SegmentSize,
            direction.X*distance,direction.Y*distance,direction.Z*distance);
        return PhysicalSight.IsClear(world,body.Doors,origin,contact)&&
            !PhysicalCorpseStacks.BlocksRay(body,origin,contact,world.SegmentSize,VoxelAddress.FromPosition(target.Position,world.SegmentSize));
    }

    public static bool TryContact(WorldVolumeQueries world,CelestialBodyState body,SpatialCoordinate origin,
        Vector3 direction,SpatialCoordinate position,float radius,float reach,out float distance)
    {
        distance=0;
        if(!origin.IsValid||!position.IsValid||!float.IsFinite(reach)||!float.IsFinite(direction.LengthSquared())||direction.LengthSquared()<.00001f||
            !float.IsFinite(radius)||radius<=0||reach<0)return false;
        direction=Vector3.Normalize(direction);
        var delta=PhysicalSight.Difference(position,origin,world.SegmentSize);
        var projection=Vector3.Dot(delta,direction);
        var perpendicular=delta.LengthSquared()-projection*projection;
        if(perpendicular>radius*radius)return false;
        var half=MathF.Sqrt(Math.Max(0,radius*radius-perpendicular));
        if(projection+half<0)return false;
        distance=Math.Max(0,projection-half);
        if(distance>reach||delta.LengthSquared()>(reach+radius)*(reach+radius))return false;
        var contact=SpatialCoordinateMath.Translate(origin,world.SegmentSize,
            direction.X*distance,direction.Y*distance,direction.Z*distance);
        return PhysicalSight.IsClear(world,body.Doors,origin,contact)&&
            !PhysicalCorpseStacks.BlocksRay(body,origin,contact,world.SegmentSize,VoxelAddress.FromPosition(position,world.SegmentSize));
    }

    private IEnumerable<Target> Targets(CelestialBodyState body,int size,PhysicalAnatomyCalibration? calibration)
    {
        foreach(var drop in body.DroppedItems.Where(d=>d.IsActive&&d.UsesPhysicalPosition))
        {
            var item=characters.GetItem(drop.ItemId);
            var box=item is not null&&item.Parts.TryGetValue(item.RootPartId,out var part)
                ?PhysicalObjectBox.FromDimensions(drop.Position,part.Width,part.Height,part.Depth)
                :PhysicalObjectBox.FromDimensions(drop.Position,.15,.15,.15);
            yield return new(drop.Id.Value,drop.Position,0,()=>PickupItem(body,drop.ItemId,()=>{drop.IsActive=false;body.DroppedItems.Remove(drop);}),box);
        }
        foreach(var chunk in body.ResourceChunks.Where(c=>c.IsActive&&c.Position.IsValid))
            yield return new(chunk.Id.Value,chunk.Position,0,()=>characters.AddResourceChunkToCurrentCharacter(chunk)
                ?RemoveChunk(body,chunk):"Cannot pick up resource",
                PhysicalObjectBox.FromDimensions(chunk.Position,chunk.Width,chunk.Height,chunk.Depth));
        foreach(var obj in body.PlacedObjects.Where(o=>o.IsActive&&o.PhysicalPosition is { IsValid:true }))
        {
            var box=PhysicalObjectBox.FromPlaced(obj);
            yield return new(obj.ObjectId,box.Center,0,()=>InteractPlaced(body,obj),box);
        }
        foreach(var corpse in body.DeadMonsters.Where(m=>m.IsActive&&m.IsDead&&m.UsesPhysicalPosition&&
            (m.CarriedKeyId.HasValue||m.ResourceChunks.Count>0)))
        {
            if(calibration is not null)
            {
                var volume=PhysicalCorpseVolume.FromCorpse(body,corpse,size,calibration.TilesPerMetre);
                yield return new(corpse.Id.Value,volume.Center,0,()=>PhysicalCorpseLoot.Loot(corpse,characters),
                    new PhysicalObjectBox(volume.Center,volume.HalfExtents*2));
            }
            else yield return new(corpse.Id.Value,PhysicalCorpseStacks.PosePosition(body,corpse,size),.4f,()=>PhysicalCorpseLoot.Loot(corpse,characters));
        }
    }

    private string InteractPlaced(CelestialBodyState body,PlacedObject obj)
    {
        if(obj.IsDeferredContent)
        {
            if(_examine is null||string.IsNullOrWhiteSpace(obj.DeferredContentTypeKey))
                return "Deferred contents unavailable: "+obj.DisplayName;
            try{_examine.HydrateDeferred(obj,obj.DeferredContentTypeKey);}
            catch(InvalidOperationException ex){return "Cannot open "+obj.DisplayName+": "+ex.Message;}
        }
        if(obj.Category == PlacedObjectCategory.BodyPart)
        {
            if(characters.GetCurrentCharacter() is not { } player ||
                !_pickup.TryPickupPhysicalBodyPart(obj,player))return "Cannot pick up "+obj.DisplayName+" - no usable hand or invalid object";
            body.PlacedObjects.Remove(obj);
            return "Picked up "+obj.DisplayName;
        }
        if(obj.Category.HasFlag(PlacedObjectCategory.Item)||
            obj.Category.HasFlag(PlacedObjectCategory.Container)&&obj.LinkedItemId.Value!=Guid.Empty)
            return PickupItem(body,obj.LinkedItemId,()=>{obj.IsActive=false;body.PlacedObjects.Remove(obj);});
        var detail=_examine?.Examine(obj);
        return detail is null?$"{obj.DisplayName} | {obj.Mass:F2} kg":
            $"{detail.FullName} | {detail.MaterialName} | {detail.Weight:F2} kg | {detail.PhysicalLifecycleState}";
    }

    private string PickupItem(CelestialBodyState body,EntityId id,Action remove)
    {
        var item=characters.GetItem(id);
        if(item is null||!item.Parts.ContainsKey(item.RootPartId))return "Item unavailable";
        if(characters.GetCurrentCharacter()?.OwnsItem(id)==true)return "Item already owned";
        if(item.OwnerCharacterId.HasValue)return "World item has inconsistent ownership";
        var containers=new ContainerService(characters.ItemStorage);
        if(!containers.TryGetIndependentTree(item,out var tree))return "Invalid item contents";
        var ids=tree.Select(i=>i.ItemId).ToHashSet();
        var worldReferences=body.DroppedItems.Count(d=>d.IsActive&&ids.Contains(d.ItemId))+
            body.PlacedObjects.Count(o=>o.IsActive&&ids.Contains(o.LinkedItemId));
        if(worldReferences!=1)return "Conflicting world item references";
        if(!characters.TryStoreWorldItem(item))return "No space";
        remove();
        return $"Picked up {item.Name}";
    }

    private static string RemoveChunk(CelestialBodyState body,ResourceChunkEntity chunk)
    {body.ResourceChunks.Remove(chunk);chunk.Position=SpatialCoordinate.None;return "Picked up resource";}

}
