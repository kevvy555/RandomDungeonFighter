using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Containers;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Monsters;

/// <summary>Legacy key-first corpse loot policy, independent of physical targeting and presentation.</summary>
public static class PhysicalCorpseLoot
{
    public static string Loot(MonsterInstance corpse,CharacterService characters)
    {
        var player=characters.GetCurrentCharacter();
        if(player is null||player.IsDead||!corpse.IsDead||!corpse.IsActive||!corpse.UsesPhysicalPosition)
            return "No accessible loot";
        var count=0;
        if(corpse.CarriedKeyId is { } key)
        {
            if(characters.GetItem(key) is not { } item)return "Corpse key unavailable";
            if(player.OwnsItem(key))return "Key already owned";
            if(item.OwnerCharacterId is { } owner&&owner!=corpse.Id)return "Corpse key ownership invalid";
            // The original loot path exposes the independently carried key, not arbitrary nested gear.
            var contained=corpse.OwnedItemIds.Concat(corpse.BodyParts.SelectMany(p=>p.WornItems.Select(w=>w.ItemId)))
                .Concat(corpse.BodyParts.Select(p=>p.HeldItemId).OfType<EntityId>()).Distinct()
                .Select(characters.GetItem).OfType<ItemInstance>()
                .Any(i=>i.Parts.Values.Any(p=>p.Compartment?.Contents.Contains(key)==true));
            if(contained)return "Corpse key is inside another item";
            var containers=new ContainerService(characters.ItemStorage);
            if(!containers.TryGetItemTree(item,out var tree)||tree.Count!=1)return "Invalid corpse key contents";
            if(!characters.TryStorePickedUpItem(item,corpse.Id))return "No space";
            corpse.CarriedKeyId=null;
            corpse.RemoveOwnedItem(key);
            while(corpse.TryReleaseItem(key)) { }
            foreach(var part in corpse.BodyParts)part.WornItems.RemoveAll(w=>w.ItemId==key);
            count++;
        }
        foreach(var chunk in corpse.ResourceChunks.Values.ToArray())
            if(characters.AddResourceChunkToCurrentCharacter(chunk))
            {
                corpse.RemoveResourceChunk(chunk.Id);
                chunk.Position=SpatialCoordinate.None;
                count++;
            }
        return count>0?$"Looted {count} item(s)":"No accessible loot";
    }
}
