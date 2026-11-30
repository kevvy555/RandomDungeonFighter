using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Animation.Clips;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using System.Numerics;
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
        if(session.IsArena||character.IsDead||character.Id!=session.CharacterId||session.LastControllerSnapshot?.Physical is null||
            !double.IsFinite(gameSeconds)||gameSeconds<0)
            throw new InvalidDataException("Invalid physical save context.");
        var snapshot=items.ToArray();
        ValidateDomain(session,character,snapshot);
        var doc=new PhysicalSaveDocument
        {
            GenerationId=Guid.NewGuid(),Session=SaveGameSerializer.ToSessionDocument(session),
            World=SaveGameSerializer.ToWorldDocument(session),Character=character.ToDto(),
            Items=new ItemsDocument{Items=snapshot.Select(i=>i.ToDto()).ToList()}
        };
        doc.Session.TotalGameSeconds=gameSeconds;
        ValidateWorldDocuments(doc);
        return doc;
    }

    public static (GameSession Session,Character Character,IReadOnlyList<ItemInstance> Items) Restore(PhysicalSaveDocument doc)
    {
        ArgumentNullException.ThrowIfNull(doc);
        if(doc.FormatVersion!=1||doc.GenerationId==Guid.Empty||doc.Session?.PhysicalMovement is null||
            doc.World is null||doc.Character is null||doc.Items?.Items is null||
            !double.IsFinite(doc.Session.TotalGameSeconds)||doc.Session.TotalGameSeconds<0)
            throw new InvalidDataException("Invalid physical save generation.");
        ValidateWorldDocuments(doc);
        var session=SaveGameSerializer.FromDocuments(doc.Session,doc.World);
        var player=doc.Character.ToDomain();
        if(player.Id!=session.CharacterId||player.IsDead)
            throw new InvalidDataException("Saved character is missing, mismatched or dead.");
        foreach(var item in doc.Items.Items)
            if(item.Parts.Select(p=>p.PartId).Distinct().Count()!=item.Parts.Count)
                throw new InvalidDataException("Duplicate saved item component.");
        var items=doc.Items.Items.Select(i=>i.ToDomain()).ToArray();
        ValidateDomain(session,player,items);
        return(session,player,items);
    }

    private static void ValidateDomain(GameSession session,Character player,IReadOnlyList<ItemInstance> items)
    {
        var index=new Dictionary<EntityId,ItemInstance>();
        foreach(var item in items)
            if(item.ItemId.Value==Guid.Empty||!index.TryAdd(item.ItemId,item))
                throw new InvalidDataException("Duplicate or invalid saved item identity.");
        var actors=session.SphereDigStates.Values.SelectMany(b=>b.Monsters.Concat(b.DeadMonsters))
            .Cast<Physical.CreatureEntity>().Prepend(player).ToArray();
        if(actors.Select(a=>a.Id).Distinct().Count()!=actors.Length)
            throw new InvalidDataException("Duplicate saved creature identity.");
        var carried=new HashSet<EntityId>();
        foreach(var actor in actors)
            ValidateActor(actor,index,carried);
        var parents=ValidateContainers(index);
        var floor=new HashSet<EntityId>();
        foreach(var body in session.SphereDigStates.Values)
        {
            foreach(var id in body.DroppedItems.Where(d=>d.IsActive).Select(d=>d.ItemId)
                .Concat(body.PlacedObjects.Where(o=>o.IsActive&&o.LinkedItemId.Value!=Guid.Empty).Select(o=>o.LinkedItemId)))
                if(!floor.Add(id)||carried.Contains(id)||parents.ContainsKey(id)||!index.TryGetValue(id,out var item)||item.OwnerCharacterId.HasValue)
                    throw new InvalidDataException("Invalid or duplicate saved floor item.");
        }
        ValidateRuntime(session,player,index);
    }
    private static void ValidateWorldDocuments(PhysicalSaveDocument doc)
    {
        var size=doc.Session.SpatialManager.SegmentSizeTiles;
        if(size<=0)throw new InvalidDataException("Invalid saved segment size.");
        var ids=new HashSet<Guid>();
        void Identity(Guid id)
        {
            if(id==Guid.Empty||!ids.Add(id))throw new InvalidDataException("Invalid or duplicated world entity identity.");
        }
        void Position(SpatialCoordinateDto? dto)
        {
            if(dto is null)throw new InvalidDataException("Missing canonical world position.");
            var p=new SpatialCoordinate(dto.SegX,dto.SegY,dto.SegZ,dto.LocalX,dto.LocalY,dto.LocalZ);
            if(!p.IsValid||SpatialCoordinateMath.Normalize(p,size)!=p)
                throw new InvalidDataException("Invalid canonical world position.");
        }
        foreach(var body in doc.World.CelestialBodyStates.Values)
        {
            foreach(var actor in body.Monsters.Concat(body.DeadMonsters??new()))
            {
                Identity(actor.Id);
                if(!actor.UsesPhysicalPosition)throw new InvalidDataException("Nonphysical monster in physical save.");
                Position(actor.Position);
            }
            foreach(var drop in body.DroppedItems)
            {
                Identity(drop.Id);
                if(!drop.UsesPhysicalPosition)throw new InvalidDataException("Nonphysical drop in physical save.");
                Position(drop.Position);
            }
            foreach(var chunk in body.ResourceChunks)
            {
                if(!Guid.TryParse(chunk.Id,out var id))throw new InvalidDataException("Invalid resource identity.");
                Identity(id);Position(chunk.Position);
            }
            foreach(var placed in body.PlacedObjects.Where(p=>p.IsActive))
            {
                Identity(placed.ObjectId);
                if(placed.SegmentX is not { } x||placed.SegmentY is not { } y||placed.SegmentZ is not { } z)
                    throw new InvalidDataException("Missing placed-object position.");
                Position(new SpatialCoordinateDto{SegX=x,SegY=y,SegZ=z,LocalX=placed.LocalX,LocalY=placed.LocalY,LocalZ=placed.LocalZ});
            }
        }
    }

    private static void ValidateActor(CreatureEntity actor,Dictionary<EntityId,ItemInstance> index,HashSet<EntityId> carried)
    {
        if(actor.Id.Value==Guid.Empty||actor.BodyParts.Select(p=>p.ComponentId).Distinct().Count()!=actor.BodyParts.Count)
            throw new InvalidDataException("Invalid saved anatomy identity.");
        foreach(var id in actor.OwnedItemIds)
        {
            if(!carried.Add(id))throw new InvalidDataException("Inventory identity is shared by multiple actors.");
            if(actor.ResourceChunks.ContainsKey(id)||actor.HeldBodyParts.ContainsKey(id))continue;
            if(!index.TryGetValue(id,out var item)||item.OwnerCharacterId is { } owner&&owner!=actor.Id)
                throw new InvalidDataException("Invalid saved inventory reference.");
        }
        foreach(var part in actor.BodyParts)
        {
            if(part.HeldItemId is { } held&&!actor.OwnsItem(held))
                throw new InvalidDataException("Invalid saved grip reference.");
            foreach(var worn in part.WornItems)
                if(!actor.OwnsItem(worn.ItemId)||!index.TryGetValue(worn.ItemId,out var item)||
                    !item.Parts.ContainsKey(worn.ItemPartId))
                    throw new InvalidDataException("Invalid saved worn component.");
        }
        if(actor is Monsters.MonsterInstance monster&&monster.CarriedKeyId is { } key)
        {
            if(!index.TryGetValue(key,out var keyItem)||keyItem.OwnerCharacterId is { } ownerId&&ownerId!=actor.Id||
                !actor.OwnsItem(key)&&!carried.Add(key))
                throw new InvalidDataException("Invalid or shared saved monster key.");
        }
    }

    private static Dictionary<EntityId,EntityId> ValidateContainers(Dictionary<EntityId,ItemInstance> index)
    {
        var parents=new Dictionary<EntityId,EntityId>();
        foreach(var item in index.Values)
            foreach(var child in item.Parts.Values.SelectMany(p=>p.Compartment?.Contents??new List<EntityId>()))
                if(!index.TryGetValue(child,out var payload)||payload.OwnerCharacterId!=item.OwnerCharacterId||
                    !parents.TryAdd(child,item.ItemId))
                    throw new InvalidDataException("Invalid or shared saved container payload.");
        foreach(var child in parents.Keys)
        {
            var seen=new HashSet<EntityId>{child};
            var current=child;
            while(parents.TryGetValue(current,out var parent))
            {
                if(!seen.Add(parent)||seen.Count>10)throw new InvalidDataException("Invalid saved container hierarchy.");
                current=parent;
            }
        }
        return parents;
    }

    private static void ValidateRuntime(GameSession session,Character player,Dictionary<EntityId,ItemInstance> index)
    {
        if(session.SavedPhysicalRuntime is not { } runtime)return;
        if(!float.IsFinite(runtime.PlayerCooldown)||runtime.PlayerCooldown<0)
            throw new InvalidDataException("Invalid saved cooldown.");
        if(runtime.ScrapCleanupDays.Any(p=>p.Value<0||!session.SphereDigStates.ContainsKey(p.Key)))
            throw new InvalidDataException("Invalid saved cleanup cadence.");
        var actions=new HashSet<Guid>();var actors=new HashSet<Guid>();
        foreach(var swing in runtime.Swings)
        {
            var direction=new Vector3(swing.X,swing.Y,swing.Z);
            if(!actions.Add(swing.ActionId)||!actors.Add(swing.AttackerId)||
                !float.IsFinite(direction.LengthSquared())||Math.Abs(direction.LengthSquared()-1)>.001f||
                !session.SphereDigStates.TryGetValue(swing.BodyId,out var body))
                throw new InvalidDataException("Invalid saved action identity, direction or body.");
            _=PhysicalSwingTimeline.Restore(swing.ActionId,swing.Duration,swing.ImpactFraction,swing.Elapsed,swing.ImpactConsumed);
            CreatureEntity? actor=swing.AttackerId==player.Id.Value?player:body.Monsters.FirstOrDefault(m=>m.Id.Value==swing.AttackerId);
            if(actor is null||actor.IsDead||swing.WeaponId is { } weapon&&!index.ContainsKey(new EntityId(weapon))||
                swing.GripStyle is { } style&&!Enum.IsDefined(typeof(GripStyle),style)||
                swing.Hands.Distinct().Count()!=swing.Hands.Count||
                swing.Hands.Any(h=>!actor.BodyParts.Any(p=>p.ComponentId.Value==h)))
                throw new InvalidDataException("Invalid saved action references.");
        }
        var aiStates=runtime.InactiveAi.ToList();
        if(runtime.Ai is { } activeAi)aiStates.Add(activeAi);
        if(aiStates.Select(s=>s.BodyId).Distinct().Count()!=aiStates.Count)
            throw new InvalidDataException("Duplicate saved AI body checkpoint.");
        foreach(var ai in aiStates)
        {
            if(!session.SphereDigStates.TryGetValue(ai.BodyId,out var state)||!float.IsFinite(ai.Accumulator)||ai.Accumulator<0||
                ai.Accumulator>=Monsters.MonsterService.AiUpdateInterval||ai.Brains.Select(b=>b.ActorId).Distinct().Count()!=ai.Brains.Count)
                throw new InvalidDataException("Invalid saved AI cadence.");
            var size=session.Config.SegmentSizeTiles;
            foreach(var brain in ai.Brains)
                if(!state.Monsters.Any(m=>m.Id.Value==brain.ActorId&&m.IsActive&&!m.IsDead)||
                    !float.IsFinite(brain.Repath)||!float.IsFinite(brain.Wander)||!float.IsFinite(brain.BlockedTime)||brain.BlockedTime<0||
                    brain.Next<0||brain.Next>(brain.Path?.Length??0)||
                    brain.LastKnown is { } last&&(!last.IsValid||SpatialCoordinateMath.Normalize(last,size)!=last)||
                    brain.Path?.Any(cell=>cell.Segment==SegmentAddress.Invalid||(uint)cell.X>=(uint)size||
                        (uint)cell.Y>=(uint)size||(uint)cell.Z>=(uint)size)==true)
                    throw new InvalidDataException("Invalid saved AI path or target.");
        }
        if(runtime.Kick is { } kick&&(kick.Creature!=player.Id.Value||!session.SphereDigStates.ContainsKey(kick.Body)||
            kick.Side is <0 or >1||!float.IsFinite(kick.Elapsed)||kick.Elapsed<0||kick.Elapsed>=LegKickClipFactory.DurationSeconds))
            throw new InvalidDataException("Invalid saved kick.");
        if(runtime.Nod is { } nod&&(nod.Creature!=player.Id.Value||!session.SphereDigStates.ContainsKey(nod.Body)||
            !float.IsFinite(nod.Elapsed)||nod.Elapsed<0||nod.Elapsed>=NodDungeonClipFactory.DurationSeconds))
            throw new InvalidDataException("Invalid saved head nod.");
    }
}
