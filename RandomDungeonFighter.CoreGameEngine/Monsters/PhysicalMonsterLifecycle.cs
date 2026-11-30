using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Doors;
using RandomDungeonFighter.CoreGameEngine.Items.Containers;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Dungeon;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Monsters;

/// <summary>Terminal creature state and physical loot transitions; no renderer ownership.</summary>
public sealed class PhysicalMonsterLifecycle(IDefinitionStore definitions,ItemStorageService? items=null)
{
    private readonly BleedService _bleed = new();
    public void TickBleeding(CelestialBodyState? body, Character? player, float seconds)
    {
        if (player is { IsDead:false } && player.BodyParts.Count>0)
            _bleed.Update(player,seconds);
        if (body is null) return;
        foreach(var monster in body.Monsters)
        {
            if (!monster.UsesPhysicalPosition || monster.IsDead || monster.State!=MonsterState.Alive) continue;
            if (monster.BodyParts.Count>0 && _bleed.Update(monster,seconds).DeathOccurred)
                monster.State=MonsterState.Dead;
            if (monster.SwingTimer>0) monster.SwingTimer=Math.Max(0,monster.SwingTimer-seconds);
        }
    }

    public void CompleteDeaths(CelestialBodyState body,WorldVolumeQueries world,
        Character? player,double gameSeconds,Random rewards)
    {
        var changed=false;
        for(var i=body.Monsters.Count-1;i>=0;i--)
        {
            var monster=body.Monsters[i];
            if (!monster.UsesPhysicalPosition || !(monster.IsDead || monster.State==MonsterState.Dead)) continue;
            Transition(body,world,monster,gameSeconds);
            if (body.DungeonScenarios.TryGetValue(monster.DungeonIndex,out var scenario) &&
                DungeonRewardService.TryComplete(scenario,monster,definitions,rewards))
                player?.CompletedDungeons.Add(DungeonRewardService.CreateRecord(scenario,DateTime.UtcNow));
            body.Monsters.RemoveAt(i);
            body.DeadMonsters.Add(monster);
            changed=true;
        }
        for(var i=body.DeadMonsters.Count-1;i>=0;i--)
        {
            var corpse=body.DeadMonsters[i];
            if(!corpse.UsesPhysicalPosition || corpse.IsActive) continue;
            if(!SpillCorpseItems(body,corpse,world.SegmentSize))continue;
            corpse.CarriedKeyId=null;
            foreach(var chunk in corpse.ResourceChunks.Values)
            {
                chunk.Position=corpse.Position;
                chunk.IsActive=true;
                if(!body.ResourceChunks.Any(c=>c.Id==chunk.Id))body.ResourceChunks.Add(chunk);
            }
            corpse.ClearResourceChunks();
            body.DeadMonsters.RemoveAt(i);
            changed=true;
        }
        if(changed) RebuildStacks(body,world.SegmentSize);
    }

    private void Transition(CelestialBodyState body,WorldVolumeQueries world,
        MonsterInstance monster,double gameSeconds)
    {
        var cell=VoxelAddress.FromPosition(monster.Position,world.SegmentSize);
        var best=cell;
        var height=StackHeight(body,cell,world.SegmentSize);
        if(height>=3)
        {
            var terrain=new TerrainMotionSolver(world,(p,r)=>PhysicalDoorCollision.IsBlocked(body.Doors,p,r,world.SegmentSize));
            foreach(var (dx,dy) in new[] { (1,0),(-1,0),(0,1),(0,-1) })
            {
                var neighbor=cell.Offset(dx,dy,0,world.SegmentSize);
                var candidateHeight=StackHeight(body,neighbor,world.SegmentSize);
                if(candidateHeight>=height || world.GetKind(neighbor)!=SegmentTileKind.Open ||
                    !world.IsSolid(neighbor.Offset(0,0,-1,world.SegmentSize))) continue;
                var p=SpatialCoordinateMath.Translate(neighbor.Center,world.SegmentSize,0,0,CollisionService.CorpseCollisionRadius-.4999);
                if(!terrain.CanOccupy(p,CollisionService.CorpseCollisionRadius))continue;
                best=neighbor;height=candidateHeight;
            }
        }
        if(best!=cell)
            monster.Position=SpatialCoordinateMath.Translate(best.Center,world.SegmentSize,0,0,CollisionService.CorpseCollisionRadius-.4999);
        monster.IsDead=true;
        // BleedService disables the live creature; a terminal creature remains
        // an active corpse until an actual corpse-destruction action removes it.
        monster.IsActive=true;
        monster.State=MonsterState.Dead;
        monster.Behavior=AiBehavior.Dead;
        monster.Tier=SimulationTier.Dormant;
        monster.DeathState ??= new DeathState();
        monster.DeathState.IsDead=true;
        monster.DeathState.DeathGameTime=gameSeconds;
        monster.DeathState.FacingAngleAtDeath=monster.FacingAngle;
        monster.DeathState.BloodColorPacked=monster.Blood.BloodColorPacked;
        monster.DeathState.StackHeight=height+1;
        monster.DeathState.ActiveTimers.Clear();
        monster.SwingTimer=0;
        foreach(var held in monster.BodyParts.Select(p=>p.HeldItemId).OfType<EntityId>().Distinct().ToArray())
        {
            if(monster.HeldBodyParts.ContainsKey(held))continue;
            if(monster.CarriedKeyId==held)continue;
            if(items is not null)
                PhysicalEquipmentDrops.DropItemTree(body,monster,held,monster.Position,world.SegmentSize,items);
            else
            {
                while(monster.TryReleaseItem(held)) { }
                monster.RemoveOwnedItem(held);
                Drop(body,monster,held,world.SegmentSize);
            }
        }
    }

    private bool SpillCorpseItems(CelestialBodyState body,MonsterInstance corpse,int size)
    {
        if(items is null)
        {
            if(corpse.CarriedKeyId is { } key)Drop(body,corpse,key,size);
            return true;
        }
        var ids=corpse.OwnedItemIds.Where(id=>!corpse.ResourceChunks.ContainsKey(id)&&!corpse.HeldBodyParts.ContainsKey(id))
            .Concat(corpse.BodyParts.SelectMany(p=>p.WornItems.Select(w=>w.ItemId)))
            .Concat(corpse.BodyParts.Select(p=>p.HeldItemId).OfType<EntityId>().Where(id=>!corpse.HeldBodyParts.ContainsKey(id)))
            .ToHashSet();
        if(corpse.CarriedKeyId is { } carried)ids.Add(carried);
        var containers=new ContainerService(items);
        var descendants=new HashSet<EntityId>();
        foreach(var id in ids)
        {
            if(items.GetItem(id) is not { } item||!containers.TryGetItemTree(item,out var tree)||
                tree.Any(e=>e.OwnerCharacterId is { } owner&&owner!=corpse.Id))return false;
            foreach(var child in tree.Skip(1))descendants.Add(child.ItemId);
        }
        var roots=ids.Where(id=>!descendants.Contains(id)).OrderBy(id=>id.Value).ToArray();
        var unique=new HashSet<EntityId>();
        foreach(var id in roots)
            if(!PhysicalEquipmentDrops.TryGetDropTree(body,corpse,id,items,out var tree)||
                tree.Any(e=>!unique.Add(e.ItemId)))return false;
        if(ids.Any(id=>!unique.Contains(id)))return false;
        foreach(var id in roots)
            if(!PhysicalEquipmentDrops.DropItemTree(body,corpse,id,corpse.Position,size,items))return false;
        foreach(var id in corpse.HeldBodyParts.Keys.ToArray())
            if(corpse.TryTakeHeldBodyPart(id,out var limb)&&limb is not null&&!body.PlacedObjects.Any(o=>o.ObjectId==id.Value))
                body.PlacedObjects.Add(limb.ToPlaced(corpse.Position));
        return true;
    }

    private static void Drop(CelestialBodyState body,MonsterInstance monster,EntityId item,int size)
    {
        if(body.DroppedItems.Any(d=>d.ItemId==item))return;
        var drop=new DroppedItemEntity { ItemId=item,SourceSpeciesId=monster.SpeciesId };
        drop.SetPhysicalLocation(monster.Position,monster.DepthLevel,monster.DungeonIndex,size);
        body.DroppedItems.Add(drop);
    }

    private static int StackHeight(CelestialBodyState body,VoxelAddress cell,int size) =>
        body.DeadMonsters.Count(c=>c.UsesPhysicalPosition && c.IsActive &&
            VoxelAddress.FromPosition(c.Position,size)==cell);

    private static void RebuildStacks(CelestialBodyState body,int size)
    {
        foreach(var group in body.DeadMonsters.Where(c=>c.UsesPhysicalPosition&&c.IsActive)
            .GroupBy(c=>VoxelAddress.FromPosition(c.Position,size)))
        {
            var height=group.Count();
            foreach(var corpse in group)
                if(corpse.DeathState is { } death)death.StackHeight=height;
        }
    }

    public void BindRestoredResources(CelestialBodyState body)
    {
        foreach(var creature in body.Monsters.Concat(body.DeadMonsters)) BindCreatureMaterials(creature);
        double Density(DefinitionId id)=>definitions.TryGetMaterial(id,out var mat)?mat.BaseProps.Density:0;
        foreach(var chunk in body.ResourceChunks.Concat(body.Monsters.Concat(body.DeadMonsters)
            .SelectMany(m=>m.ResourceChunks.Values)))
            if(!chunk.HasDensityResolver) chunk.BindDensityResolver(Density);
    }
    public void BindCreatureMaterials(CreatureEntity creature)
    {
        double Density(DefinitionId id)=>definitions.TryGetMaterial(id,out var mat)?mat.BaseProps.Density:0;
        foreach(var part in creature.BodyParts)
            if(!part.HasDensityResolver)part.BindDensityResolver(Density);
        foreach(var chunk in creature.ResourceChunks.Values)
            if(!chunk.HasDensityResolver)chunk.BindDensityResolver(Density);
        creature.ResolveSurfaceHardness(definitions);
        // New saves retain the saved blood state. Only repair a never-initialized
        // living anatomy whose mass was unavailable before its definitions were bound.
        if(!creature.IsDead&&creature.BodyParts.Count>0&&creature.Blood.TotalVolume<=0&&creature.Mass>0)
            creature.RecalculateBlood();
    }
}
