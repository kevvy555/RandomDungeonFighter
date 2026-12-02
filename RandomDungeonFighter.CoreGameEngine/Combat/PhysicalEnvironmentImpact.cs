using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Doors;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Sound;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Items.Facade;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Combat;

/// <summary>Resolve one nearest environmental impact through the existing mining economy.</summary>
internal sealed class PhysicalEnvironmentImpact(IDefinitionStore definitions,IDerivedStatsService derived,ItemStorageService items)
{
    private readonly IMiningSwingOrchestrator _mining=ItemSystemFacadeFactory.CreateMiningOrchestrator(definitions,derived);
    private readonly MiningDamageService _damage=new(definitions,derived);
    private readonly MiningYieldService _yield=new(definitions);

    public string Resolve(GameSessionController controller,CelestialBodyState body,WorldVolumeQueries world,
        Character player,ItemInstance weapon,SpatialCoordinate origin,Vector3 direction,float reach,long tick,double gameSeconds,out GameSoundId? sound)
    {
        sound=null;
        var voxel=VoxelRaycast.FirstSolid(world,origin,direction,reach);
        var door=PhysicalSight.FirstDoor(world,body.Doors,origin,direction,reach);
        var hitDoor=door is { } d&&(voxel is null||d.Distance<voxel.Value.Distance);
        var targetDistance=hitDoor?door!.Value.Distance:voxel?.Distance??reach;
        var target=SpatialCoordinateMath.Translate(origin,world.SegmentSize,direction.X*targetDistance,direction.Y*targetDistance,direction.Z*targetDistance);
        var stackBlocked=PhysicalCorpseStacks.BlocksRay(body,origin,target,world.SegmentSize);
        if(stackBlocked||!hitDoor&&voxel is null)
            return Miss(player,weapon,stackBlocked?"Corpse stack blocks impact":"Miss",out sound);
        return Apply(controller,body,world,player,weapon,origin,hitDoor?null:voxel?.Cell,
            hitDoor?door!.Value.Door:null,null,tick,gameSeconds,out sound);
    }

    public string ResolvePhysical(GameSessionController controller,CelestialBodyState body,WorldVolumeQueries world,
        Character player,ItemInstance weapon,SpatialCoordinate origin,PhysicalWeaponContact? contact,long tick,
        double gameSeconds,out GameSoundId? sound)
    {
        if(contact is null||contact.Creature is not null||
            contact.Door is not {IsAlive:true}&&(contact.Terrain is not { } cell||!world.IsSolid(cell)))
            return Miss(player,weapon,"Miss",out sound);
        return Apply(controller,body,world,player,weapon,origin,contact.Terrain,contact.Door,
            contact.WeaponPartId,tick,gameSeconds,out sound);
    }

    private string Miss(Character player,ItemInstance weapon,string message,out GameSoundId? sound)
    {
        sound=null;
        var cost=SwingStaminaCost.Compute(player,derived.ComputeItem(weapon,player,definitions),derived,definitions,CombatTuning.Default);
        if(player.StaminaCurrent<cost)return "Not enough stamina.";
        player.StaminaCurrent-=cost;
        sound=GameSoundId.WeaponMiss;
        return message;
    }

    private string Apply(GameSessionController controller,CelestialBodyState body,WorldVolumeQueries world,
        Character player,ItemInstance weapon,SpatialCoordinate origin,VoxelAddress? voxel,DoorInstance? door,
        EntityId? contactPart,long tick,double gameSeconds,out GameSoundId? sound)
    {
        sound=null;
        if(controller.Session.IsArena)
        {
            var cost=SwingStaminaCost.Compute(player,derived.ComputeItem(weapon,player,definitions),derived,definitions,CombatTuning.Default);
            if(player.StaminaCurrent<cost)return "Not enough stamina.";
            player.StaminaCurrent-=cost;
            sound=GameSoundId.WeaponHit;
            return "Arena wall - indestructible";
        }
        var material=door is not null?door.MaterialId:world.GetSolidMaterial(voxel!.Value);
        if(material is not { } materialId||!definitions.GetAllMaterials().Any(m=>m.Id==materialId))return "Unknown target material";
        var result=_mining.ExecuteSwing(new(player,weapon,materialId,_damage.GetOreHardness(materialId),tick,
            InjuryStrengthMultiplier:controller.GetInjuryModifiers(player).StrengthMultiplier){PhysicalContactPartId=contactPart});
        if(!result.Succeeded)return result.BlockReason.ToString();
        sound=GameSoundId.WeaponHit;
        items.StoreItem(result.UpdatedWeapon);
        var retained=PhysicalCombatDrops.PlaceDetachedParts(body,origin,result,items,gameSeconds,
            id=>definitions.TryGetMaterial(id,out var definition)?definition.BaseProps.Density:0,
            controller.GetPhysicalPlayerView().Context==PhysicalMovementContext.Surface?WorldObjects.PlacedLocationContext.Surface:WorldObjects.PlacedLocationContext.Dungeon);
        if(!double.IsFinite(result.EffectiveDamage)||result.EffectiveDamage<=0)return "No effective damage";
        if(door is not null)
        {
            var panel=door;
            panel.ApplyDamage(result.EffectiveDamage);
            if(!panel.IsAlive)
            {
                var destroyed=body.Doors.DestroyDoor(panel.DoorId,body);
                if(destroyed is { } recovered&&definitions.TryGetMaterial(recovered,out var definition)&&
                    definition.BaseProps.Density>0)
                {
                    var salvage=ResourceChunkService.CreateFromMass(recovered,1,definition.BaseProps.Density,.7);
                    var existing=player.ResourceChunks.Values.FirstOrDefault(c=>ResourceChunkService.CanMerge(c,salvage));
                    if(existing is not null)ResourceChunkService.Merge(existing,salvage);
                    else player.AddResourceChunk(salvage);
                }
            }
            return panel.IsAlive?"Door damaged":"Door destroyed";
        }
        var mined=controller.HitPhysicalVoxel(voxel!.Value,result.EffectiveDamage,_damage.ComputeOreResistance(materialId));
        if(mined.Success&&mined.RemovedVolume>0&&_yield.CreateChunkYield(mined) is { } chunk)
        {
            chunk.Position=PhysicalMiningYieldPlacement.Find(world,body.Doors,origin,unchecked((int)tick));
            chunk.IsActive=true;body.ResourceChunks.Add(chunk);
        }
        var condition=retained>0?" | Detached component retained - invalid contents":result.WeaponBroken?" | Weapon broken":result.PartsDetached.Count>0?" | Weapon part detached":
            result.WeaponConditionAfter<.25&&result.WeaponConditionBefore>=.25?" | Weapon critical":
            result.WeaponConditionAfter<.5&&result.WeaponConditionBefore>=.5?" | Weapon damaged":string.Empty;
        return (mined.Success?(mined.VoxelBroken?"Terrain broken":$"Terrain HP: {mined.RemainingHp:F1}"):"No terrain impact")+condition;
    }
}
