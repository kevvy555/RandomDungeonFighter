using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Monsters;

namespace RandomDungeonFighter.CoreGameEngine.Spatial;

/// <summary>Live corpse stack queries in canonical voxels. No persistent second stack grid.</summary>
public static class PhysicalCorpseStacks
{
    public static bool IsPresent(MonsterInstance corpse)=>corpse.UsesPhysicalPosition&&corpse.IsActive&&corpse.Position.IsValid;

    public static int Height(CelestialBodyState body,VoxelAddress cell,int size)=>
        body.DeadMonsters.Count(c=>IsPresent(c)&&VoxelAddress.FromPosition(c.Position,size)==cell);

    public static IEnumerable<VoxelAddress> BlockingCells(CelestialBodyState body,int size)=>
        body.DeadMonsters.Where(IsPresent).GroupBy(c=>VoxelAddress.FromPosition(c.Position,size))
            .Where(g=>g.Count()>=2).Select(g=>g.Key);

    public static void Rebuild(CelestialBodyState body,int size)
    {
        foreach(var group in body.DeadMonsters.Where(IsPresent).GroupBy(c=>VoxelAddress.FromPosition(c.Position,size)))
        {
            var height=group.Count();
            foreach(var corpse in group)
                if(corpse.DeathState is { } death)death.StackHeight=height;
        }
    }

    /// <summary>Two or more corpses block the occupied voxel. A ray may reach its
    /// intended corpse stack, but cannot pass through an intervening stack.</summary>
    public static bool BlocksRay(CelestialBodyState body,SpatialCoordinate from,SpatialCoordinate to,
        int size,VoxelAddress? allowedTarget=null)
    {
        var delta=PhysicalSight.Difference(to,from,size);
        var source=VoxelAddress.FromPosition(from,size);
        foreach(var cell in BlockingCells(body,size))
        {
            if(cell==source||cell==allowedTarget)continue;
            var origin=PhysicalSight.Difference(from,cell.Center,size);
            if(PhysicalSight.IntersectsBox(origin,delta,new Vector3(-.5f),new Vector3(.5f)))return true;
        }
        return false;
    }
}
