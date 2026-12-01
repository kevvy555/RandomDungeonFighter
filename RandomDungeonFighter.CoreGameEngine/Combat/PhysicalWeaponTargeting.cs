using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Doors;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Combat;

/// <summary>A witnessed intersection on an actual intact weapon component.
/// Exactly one target kind is populated. Distance is measured from the palm,
/// not the actor center or camera.</summary>
public sealed record PhysicalWeaponContact(EntityId WeaponPartId,SpatialCoordinate Position,float Distance,
    PhysicalMeleeContact? Creature=null,VoxelAddress? Terrain=null,DoorInstance? Door=null);

/// <summary>Discrete impact-pose contact query. Every accepted witness lies
/// within a rendered weapon box. A bounded 3x3x3 sample of each part is probed
/// from the actual palm through its box; occlusion is checked before accepting
/// a witness. This is not continuous collision detection or exhaustive box
/// overlap: grazing contacts between probes may be missed.</summary>
public static class PhysicalWeaponTargeting
{
    private const float Epsilon=.00001f;
    private static readonly float[] Samples=[-.5f,0,.5f];

    public static PhysicalWeaponContact? FirstContact(WorldVolumeQueries world,CelestialBodyState body,
        SpatialCoordinate actorCenter,PhysicalRigFrame frame,PhysicalRigSnapshot rig,
        PhysicalHeldWeaponPose weapon,IEnumerable<PhysicalMeleeCandidate> candidates)
    {
        if(!actorCenter.IsValid||rig.IsDead||!float.IsFinite(rig.Scale)||rig.Scale<=0)return null;
        var size=world.SegmentSize;
        var palm=weapon.WorldPoint(rig,frame,actorCenter,size,weapon.Palm);
        // A palm already behind an obstruction cannot reach around it by
        // starting the weapon ray on the far side.
        if(world.IsSolid(palm)||!PhysicalSight.IsClear(world,body.Doors,actorCenter,palm)||
            PhysicalCorpseStacks.BlocksRay(body,actorCenter,palm,size))return null;
        var targets=candidates.ToArray();
        var blockingCells=PhysicalCorpseStacks.BlockingCells(body,size).ToArray();
        PhysicalWeaponContact? best=null;
        foreach(var part in weapon.Parts.OrderBy(p=>p.PartId.Value))
        {
            if(!Matrix4x4.Invert(part.MeshTransform,out var inverse))continue;
            var localPalm=Vector3.Transform(weapon.Palm,inverse);
            foreach(var x in Samples)
            foreach(var y in Samples)
            foreach(var z in Samples)
            {
                var sample=new Vector3(x,y,z);
                var rigPoint=Vector3.Transform(sample,part.MeshTransform);
                var delta=frame.ToWorld(rigPoint-weapon.Palm)*rig.Scale;
                var length=delta.Length();
                if(!float.IsFinite(length)||length<Epsilon||length>10000)continue;
                // The ray may run through empty space before reaching a
                // disconnected assembly part. Do not report hits in that gap.
                if(!PhysicalSight.IntersectsBox(localPalm,sample-localPalm,new Vector3(-.5f),
                    new Vector3(.5f),out var fraction))continue;
                var entry=Math.Clamp(fraction,0,1)*length;
                var direction=delta/length;
                var contact=Probe(world,body,palm,direction,length,entry,part.PartId,targets,blockingCells);
                if(contact is not null&&Earlier(contact,best))best=contact;
            }
        }
        return best;
    }

    /// <summary>Return the first witnessed contact in chronological strike
    /// sample order. Never choose a later closer hit through an earlier wall.</summary>
    public static PhysicalWeaponContact? FirstStrikeContact(WorldVolumeQueries world,CelestialBodyState body,
        SpatialCoordinate actorCenter,PhysicalRigFrame frame,
        IEnumerable<(PhysicalRigSnapshot Rig,PhysicalHeldWeaponPose Weapon)> samples,
        IEnumerable<PhysicalMeleeCandidate> candidates)
    {
        var targets=candidates.ToArray();
        foreach(var (rig,weapon) in samples)
            if(FirstContact(world,body,actorCenter,frame,rig,weapon,targets) is { } hit)return hit;
        return null;
    }

    private static bool Earlier(PhysicalWeaponContact candidate,PhysicalWeaponContact? current)
    {
        if(current is null||candidate.Distance<current.Distance-Epsilon)return true;
        if(Math.Abs(candidate.Distance-current.Distance)>Epsilon)return false;
        // Solid obstruction wins a tie. Stable part ordering handles the
        // remaining equal-distance cases without relying on collection order.
        return candidate.Creature is null&&current.Creature is not null;
    }

    private static PhysicalWeaponContact? Probe(WorldVolumeQueries world,CelestialBodyState body,
        SpatialCoordinate palm,Vector3 direction,float length,float entry,EntityId part,
        PhysicalMeleeCandidate[] targets,VoxelAddress[] blockingCells)
    {
        var size=world.SegmentSize;
        var voxel=VoxelRaycast.FirstSolid(world,palm,direction,length);
        var door=PhysicalSight.FirstDoor(world,body.Doors,palm,direction,length);
        var hitDoor=door is { } d&&(voxel is null||d.Distance<voxel.Value.Distance);
        var obstruction=hitDoor?door!.Value.Distance:(float)(voxel?.Distance??float.PositiveInfinity);
        var creature=PhysicalMeleeTargeting.FirstContact(world,body,palm,direction,length,targets);
        if(creature is { } hit&&hit.Distance<obstruction-Epsilon)
        {
            // If a nearer creature is encountered in empty space before this
            // component, it obstructs the probe but is not a weapon hit.
            if(hit.Distance+Epsilon<entry)
            {
                // A box may start inside the same anatomical target. Verify
                // an actual interior witness at entry, rather than falsely
                // reporting the earlier contact in empty assembly space.
                if(entry>=obstruction-Epsilon)return null;
                var entryPoint=SpatialCoordinateMath.Translate(palm,size,direction.X*entry,direction.Y*entry,direction.Z*entry);
                var overlapping=PhysicalMeleeTargeting.FirstContact(world,body,entryPoint,direction,
                    Math.Max(Epsilon,length-entry),targets.Where(c=>c.Creature==hit.Creature));
                if(overlapping is not { } inside||inside.Distance>Epsilon||
                   PhysicalCorpseStacks.BlocksRay(blockingCells,palm,entryPoint,size,
                       inside.Creature.IsDead?VoxelAddress.FromPosition(targets.First(c=>c.Creature==inside.Creature).Position,size):null))
                    return null;
                return new(part,entryPoint,entry,Creature:inside with {Position=entryPoint,Distance=entry});
            }
            return new(part,hit.Position,hit.Distance,Creature:hit);
        }
        if(!float.IsFinite(obstruction)||obstruction+Epsilon<entry||obstruction>length+Epsilon)return null;
        var point=SpatialCoordinateMath.Translate(palm,size,
            direction.X*obstruction,direction.Y*obstruction,direction.Z*obstruction);
        if(PhysicalCorpseStacks.BlocksRay(blockingCells,palm,point,size))return null;
        return hitDoor?new(part,point,obstruction,Door:door!.Value.Door):
            new(part,point,obstruction,Terrain:voxel!.Value.Cell);
    }
}
