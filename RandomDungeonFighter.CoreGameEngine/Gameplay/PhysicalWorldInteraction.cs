using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Sound;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Monsters;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

/// <summary>Canonical proximity and occlusion checks before committing existing pickup/door operations.</summary>
public sealed class PhysicalWorldInteraction(CharacterService characters)
{
    private const float Reach=1.5f;
    private const float DoorReach=1.8f;
    private sealed record Target(Guid Id,SpatialCoordinate Position,float Radius,Func<string> Interact);

    public string Interact(GameSessionController controller,Vector3 direction,Action<PhysicalSoundCue>? sound=null)
    {
        var player=characters.GetCurrentCharacter();
        var body=controller.CurrentDigState;
        var view=controller.GetPhysicalPlayerView();
        if(player is null||player.IsDead||body is null||!float.IsFinite(direction.LengthSquared())||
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
        foreach(var target in Targets(body,player).OrderBy(t=>t.Id))
        {
            if(!TryContact(world,body,view.Position,direction,target.Position,target.Radius,nearest,out var distance))continue;
            nearest=distance;best=target;
        }
        if(best is not null)return best.Interact();
        if(door is { } panel&&panel.Distance<=doorLimit)
        {
            var leaf=panel.Door;
            if(leaf.IsLocked)
            {
                if(leaf.LinkedKeyId is not { } key||!player.OwnsItem(key)||characters.GetItem(key) is null||!body.Doors.UnlockDoor(leaf.DoorId,key))
                    return "Locked - key required";
                characters.RemoveItemFromInventory(key);
                player.TryReleaseItem(key);
                player.RemoveOwnedItem(key);
                characters.ItemStorage.RemoveItem(key);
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

    public static bool TryContact(WorldVolumeQueries world,CelestialBodyState body,SpatialCoordinate origin,
        Vector3 direction,SpatialCoordinate position,float radius,float reach,out float distance)
    {
        distance=0;
        if(!position.IsValid||!float.IsFinite(direction.LengthSquared())||direction.LengthSquared()<.00001f||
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
        return PhysicalSight.IsClear(world,body.Doors,origin,contact);
    }

    private IEnumerable<Target> Targets(CelestialBodyState body,Character player)
    {
        foreach(var drop in body.DroppedItems.Where(d=>d.IsActive&&d.UsesPhysicalPosition))
            yield return new(drop.Id.Value,drop.Position,.22f,()=>PickupItem(drop.ItemId,()=>body.DroppedItems.Remove(drop)));
        foreach(var chunk in body.ResourceChunks.Where(c=>c.IsActive))
            yield return new(chunk.Id.Value,chunk.Position,.2f,()=>characters.AddResourceChunkToCurrentCharacter(chunk)
                ?RemoveChunk(body,chunk):"Cannot pick up resource");
        foreach(var obj in body.PlacedObjects.Where(o=>o.IsActive&&o.PhysicalPosition.HasValue&&
            o.Category.HasFlag(PlacedObjectCategory.Item)))
            yield return new(obj.ObjectId,obj.PhysicalPosition!.Value,.22f,()=>PickupItem(obj.LinkedItemId,()=>body.PlacedObjects.Remove(obj)));
        foreach(var corpse in body.DeadMonsters.Where(m=>m.IsActive&&m.UsesPhysicalPosition))
            yield return new(corpse.Id.Value,corpse.Position,.4f,()=>Loot(corpse,player));
    }

    private string PickupItem(EntityId id,Action remove)
    {
        var item=characters.GetItem(id);
        if(item is null)return "Item unavailable";
        if(!characters.TryStorePickedUpItem(item))return "No space";
        item.WorldPresence=null;
        characters.ItemStorage.StoreItem(item);
        remove();
        return $"Picked up {item.Name}";
    }

    private static string RemoveChunk(CelestialBodyState body,ResourceChunkEntity chunk)
    {body.ResourceChunks.Remove(chunk);chunk.Position=SpatialCoordinate.None;return "Picked up resource";}

    private string Loot(MonsterInstance corpse,Character player)
    {
        var count=0;
        if(corpse.CarriedKeyId is { } key&&characters.GetItem(key) is { } item&&characters.TryStorePickedUpItem(item))
        {
            corpse.CarriedKeyId=null;corpse.RemoveOwnedItem(key);count++;
        }
        foreach(var chunk in corpse.ResourceChunks.Values.ToArray())
            if(characters.AddResourceChunkToCurrentCharacter(chunk))
            {corpse.RemoveResourceChunk(chunk.Id);chunk.Position=SpatialCoordinate.None;count++;}
        return count>0?$"Looted {count} item(s)":"No accessible loot";
    }
}
