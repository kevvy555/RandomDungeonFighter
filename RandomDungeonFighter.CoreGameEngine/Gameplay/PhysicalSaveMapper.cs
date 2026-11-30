using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Mapping;
using RandomDungeonFighter.CoreGameEngine.Models;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

/// <summary>Capture/validate the complete committed physical generation before publishing live state.</summary>
public static class PhysicalSaveMapper
{
    public static PhysicalSaveDocument Capture(GameSession session,Character character,
        IEnumerable<ItemInstance> items,double gameSeconds)
    {
        if(character.Id!=session.CharacterId||session.LastControllerSnapshot?.Physical is null||
            !double.IsFinite(gameSeconds)||gameSeconds<0)
            throw new InvalidDataException("Invalid physical save context.");
        var doc=new PhysicalSaveDocument
        {
            GenerationId=Guid.NewGuid(),Session=SaveGameSerializer.ToSessionDocument(session),
            World=SaveGameSerializer.ToWorldDocument(session),Character=character.ToDto(),
            Items=new ItemsDocument{Items=items.Select(i=>i.ToDto()).ToList()}
        };
        doc.Session.TotalGameSeconds=gameSeconds;
        return doc;
    }

    public static (GameSession Session,Character Character,IReadOnlyList<ItemInstance> Items) Restore(PhysicalSaveDocument doc)
    {
        ArgumentNullException.ThrowIfNull(doc);
        if(doc.FormatVersion!=1||doc.GenerationId==Guid.Empty||doc.Session.PhysicalMovement is null||
            !double.IsFinite(doc.Session.TotalGameSeconds)||doc.Session.TotalGameSeconds<0)
            throw new InvalidDataException("Invalid physical save generation.");
        var session=SaveGameSerializer.FromDocuments(doc.Session,doc.World);
        var player=doc.Character.ToDomain();
        if(player.Id!=session.CharacterId||player.IsDead)
            throw new InvalidDataException("Saved character is missing, mismatched or dead.");
        var items=doc.Items.Items.Select(i=>i.ToDomain()).ToArray();
        var index=new Dictionary<EntityId,ItemInstance>();
        foreach(var item in items)
            if(item.ItemId.Value==Guid.Empty||!index.TryAdd(item.ItemId,item))
                throw new InvalidDataException("Duplicate or invalid saved item identity.");
        var actors=session.SphereDigStates.Values.SelectMany(b=>b.Monsters.Concat(b.DeadMonsters))
            .Cast<Physical.CreatureEntity>().Prepend(player).ToArray();
        if(actors.Select(a=>a.Id).Distinct().Count()!=actors.Length)
            throw new InvalidDataException("Duplicate saved creature identity.");
        foreach(var actor in actors)
            foreach(var id in actor.OwnedItemIds.Where(id=>!actor.ResourceChunks.ContainsKey(id)&&!actor.HeldBodyParts.ContainsKey(id)))
                if(!index.TryGetValue(id,out var item)||item.OwnerCharacterId is { } owner&&owner!=actor.Id)
                    throw new InvalidDataException("Invalid saved inventory reference.");
        var floor=new HashSet<EntityId>();
        foreach(var body in session.SphereDigStates.Values)
        {
            foreach(var id in body.DroppedItems.Where(d=>d.IsActive).Select(d=>d.ItemId)
                .Concat(body.PlacedObjects.Where(o=>o.IsActive&&o.LinkedItemId.Value!=Guid.Empty).Select(o=>o.LinkedItemId)))
                if(!floor.Add(id)||!index.TryGetValue(id,out var item)||item.OwnerCharacterId.HasValue)
                    throw new InvalidDataException("Invalid or duplicate saved floor item.");
        }
        return(session,player,items);
    }
}
