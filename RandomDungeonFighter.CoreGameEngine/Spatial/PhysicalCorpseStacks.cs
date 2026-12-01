using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Animation;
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

    /// <summary>Blocking stacks occupy the same canonical voxel for movement and sight.
    /// Test the mover's terrain-clearance box, including neighboring cells.</summary>
    public static bool BlocksVolume(CelestialBodyState body,SpatialCoordinate center,float radius,int size)
    {
        return BlocksVolume(body,center,new Vector3(radius),size);
    }

    public static bool BlocksVolume(CelestialBodyState body,SpatialCoordinate center,Vector3 halfExtents,int size)
    {
        if(!float.IsFinite(halfExtents.LengthSquared())||halfExtents.X<=0||halfExtents.Y<=0||halfExtents.Z<=0)
            throw new ArgumentOutOfRangeException(nameof(halfExtents));
        if(body.DeadMonsters.Count<2)return false;
        var nearby=new HashSet<VoxelAddress>();
        var extent=new Vector3(.5f)+halfExtents;
        foreach(var corpse in body.DeadMonsters)
        {
            if(!IsPresent(corpse))continue;
            var cell=VoxelAddress.FromPosition(corpse.Position,size);
            var (x,y,z)=SpatialCoordinateMath.RelativeTo(center,cell.Center,size);
            if(Math.Abs(x)>=extent.X-1e-7||Math.Abs(y)>=extent.Y-1e-7||Math.Abs(z)>=extent.Z-1e-7)continue;
            if(!nearby.Add(cell))return true;
        }
        return false;
    }

    /// <summary>An existing overlap may be escaped, but never deepened or used to
    /// enter a different blocking stack. Useful when a corpse forms under a creature.</summary>
    public static bool AllowsMotion(CelestialBodyState body,SpatialCoordinate start,SpatialCoordinate end,float radius,int size)
        =>AllowsMotion(body,start,end,new Vector3(radius),size);

    public static bool AllowsMotion(CelestialBodyState body,SpatialCoordinate start,SpatialCoordinate end,Vector3 halfExtents,int size)
    {
        if(!BlocksVolume(body,end,halfExtents,size))return true;
        foreach(var cell in BlockingCells(body,size))
        {
            double Penetration(SpatialCoordinate position)
            {
                var (x,y,z)=SpatialCoordinateMath.RelativeTo(position,cell.Center,size);
                return Math.Max(0,Math.Min(.5+halfExtents.X-Math.Abs(x),Math.Min(.5+halfExtents.Y-Math.Abs(y),.5+halfExtents.Z-Math.Abs(z))));
            }
            var after=Penetration(end);
            if(after>1e-7&&after>=Penetration(start)-1e-7)return false;
        }
        return true;
    }

    public static void Rebuild(CelestialBodyState body,int size)
    {
        foreach(var group in body.DeadMonsters.Where(IsPresent).GroupBy(c=>VoxelAddress.FromPosition(c.Position,size)))
        {
            var height=group.Count();
            foreach(var corpse in group)
                if(corpse.DeathState is { } death)death.StackHeight=height;
        }
    }

    /// <summary>Shared render/contact anchor for the current stack. The actor's
    /// canonical occupied voxel stays unchanged. Separate layers remain inside that voxel.</summary>
    public static SpatialCoordinate PosePosition(CelestialBodyState body,MonsterInstance corpse,int size)
    {
        if(!IsPresent(corpse))return corpse.Position;
        var cell=VoxelAddress.FromPosition(corpse.Position,size);
        var stack=body.DeadMonsters.Where(c=>IsPresent(c)&&VoxelAddress.FromPosition(c.Position,size)==cell)
            .OrderBy(c=>c.DeathState?.DeathGameTime??0).ThenBy(c=>c.Id.Value).ToArray();
        var index=Array.IndexOf(stack,corpse);
        if(index<0||stack.Length<2)return corpse.Position;
        var (_,_,z)=SpatialCoordinateMath.RelativeTo(corpse.Position,cell.Center,size);
        var step=Math.Min(.20,Math.Max(0,.46-z)/(stack.Length-1));
        return SpatialCoordinateMath.Translate(corpse.Position,size,0,0,index*step);
    }

    /// <summary>Calibrated lying anchor. Preserve the occupied cell and
    /// horizontal position; place the actual rest thickness above its floor.
    /// Deterministic chronological layers use physical thickness when it fits.
    /// Overflow stacks retain cell membership by compressing layer spacing,
    /// never by rescaling the individual corpse meshes.</summary>
    public static SpatialCoordinate PosePosition(CelestialBodyState body,MonsterInstance corpse,int size,float tilesPerMetre)
    {
        if(!float.IsFinite(tilesPerMetre)||tilesPerMetre<=0)throw new ArgumentOutOfRangeException(nameof(tilesPerMetre));
        if(!IsPresent(corpse))return corpse.Position;
        var cell=VoxelAddress.FromPosition(corpse.Position,size);
        var stack=body.DeadMonsters.Where(c=>IsPresent(c)&&VoxelAddress.FromPosition(c.Position,size)==cell)
            .OrderBy(c=>c.DeathState?.DeathGameTime??0).ThenBy(c=>c.Id.Value).ToArray();
        var index=Array.IndexOf(stack,corpse);
        if(index<0)return corpse.Position;
        var heights=stack.Select(c=>Math.Max(.0002f,
            CreatureRigLayout.Build(c.BodyParts).BoundsSize.Z*tilesPerMetre)).ToArray();
        var total=heights.Sum();
        var offset=heights.Take(index).Sum()+heights[index]*.5f;
        // If the stack overflows its one-cell reservation, distribute center
        // positions within the cell; the existing blocking policy remains.
        if(total>1)
        {
            var first=heights[0]*.5f;
            var last=heights[^1]*.5f;
            var available=Math.Max(0,1-first-last);
            var span=Math.Max(.0001f,total-first-last);
            offset=first+(offset-first)/span*available;
        }
        offset=Math.Clamp(offset,.0001f,.9999f);
        var (_,_,relativeZ)=SpatialCoordinateMath.RelativeTo(corpse.Position,cell.Center,size);
        return SpatialCoordinateMath.Translate(corpse.Position,size,0,0,offset-.5-relativeZ);
    }

    /// <summary>Two or more corpses block the occupied voxel. A ray may reach its
    /// intended corpse stack, but cannot pass through an intervening stack.</summary>
    public static bool BlocksRay(CelestialBodyState body,SpatialCoordinate from,SpatialCoordinate to,
        int size,VoxelAddress? allowedTarget=null)=>
        BlocksRay(BlockingCells(body,size),from,to,size,allowedTarget);

    public static bool BlocksRay(IEnumerable<VoxelAddress> blockingCells,SpatialCoordinate from,SpatialCoordinate to,
        int size,VoxelAddress? allowedTarget=null)
    {
        if(!from.IsValid||!to.IsValid)return true;
        var delta=PhysicalSight.Difference(to,from,size);
        var source=VoxelAddress.FromPosition(from,size);
        foreach(var cell in blockingCells)
        {
            if(cell==source||cell==allowedTarget)continue;
            var origin=PhysicalSight.Difference(from,cell.Center,size);
            if(PhysicalSight.IntersectsBox(origin,delta,new Vector3(-.5f),new Vector3(.5f)))return true;
        }
        return false;
    }
}
