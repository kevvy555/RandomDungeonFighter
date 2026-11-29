using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Pathfinding;

/// <summary>Bounded A* over the live carved volume. No persistent navigation mesh or second terrain store.</summary>
public sealed class PhysicalPathfinder(WorldVolumeQueries world, TerrainMotionSolver motion)
{
    private static readonly (int X,int Y,int Z)[] Steps =
        [(1,0,0),(-1,0,0),(0,1,0),(0,-1,0),(0,0,1),(0,0,-1)];
    public const int MaxExpansions = 2000;

    public VoxelAddress[]? FindPath(VoxelAddress start,VoxelAddress goal,float radius,
        bool excludeStairsAndShafts=false,Func<VoxelAddress,bool>? extraBlocked=null)
    {
        if (!Walkable(start,radius,excludeStairsAndShafts,extraBlocked) ||
            !Walkable(goal,radius,excludeStairsAndShafts,extraBlocked)) return null;
        var open=new PriorityQueue<(VoxelAddress Cell,int Cost),double>();
        var cost=new Dictionary<VoxelAddress,int>{{start,0}};
        var previous=new Dictionary<VoxelAddress,VoxelAddress>();
        open.Enqueue((start,0),Heuristic(start,goal));
        var expansions=0;
        while(open.TryDequeue(out var entry,out _) && expansions<MaxExpansions)
        {
            if(cost[entry.Cell]!=entry.Cost) continue;
            expansions++;
            if(entry.Cell==goal) return Reconstruct(previous,goal);
            foreach(var next in Neighbors(entry.Cell,radius,excludeStairsAndShafts,extraBlocked))
            {
                var nextCost=entry.Cost+1;
                if(cost.TryGetValue(next,out var existing)&&existing<=nextCost)continue;
                cost[next]=nextCost;
                previous[next]=entry.Cell;
                open.Enqueue((next,nextCost),nextCost+Heuristic(next,goal));
            }
        }
        return null;
    }

    public bool IsValidLink(VoxelAddress from,VoxelAddress to,float radius,
        bool excludeStairsAndShafts=false,Func<VoxelAddress,bool>? extraBlocked=null)
    {
        if(!Walkable(from,radius,excludeStairsAndShafts,extraBlocked))return false;
        return Neighbors(from,radius,excludeStairsAndShafts,extraBlocked).Contains(to);
    }

    private IEnumerable<VoxelAddress> Neighbors(VoxelAddress cell,float radius,bool exclude,
        Func<VoxelAddress,bool>? blocked)
    {
        foreach(var (x,y,z) in Steps)
        {
            var next=cell.Offset(x,y,z,world.SegmentSize);
            if(!Walkable(next,radius,exclude,blocked))continue;
            if(z!=0 && (exclude||!IsVertical(cell)&&!IsVertical(next)))continue;
            if(!TryGetWaypoint(cell,radius,out var from)||!TryGetWaypoint(next,radius,out var to))continue;
            var (dx,dy,dz)=SpatialCoordinateMath.RelativeTo(to,from,world.SegmentSize);
            // A route must be executable by the same swept clearance solver.
            // On horizontal links both endpoints have a floor or an explicit connector.
            var reached=motion.Sweep(from,new Vector3((float)dx,(float)dy,(float)dz),radius,false);
            var delta=SpatialCoordinateMath.RelativeTo(reached,to,world.SegmentSize);
            if(Math.Abs(delta.X)+Math.Abs(delta.Y)+Math.Abs(delta.Z)<.001)yield return next;
        }
    }

    private bool Walkable(VoxelAddress cell,float radius,bool exclude,Func<VoxelAddress,bool>? blocked)
        =>world.GetKind(cell)==SegmentTileKind.Open && (!exclude||!IsVertical(cell))
          && !(blocked?.Invoke(cell)??false) && TryGetWaypoint(cell,radius,out _);

    /// <summary>Canonical center for a ground navigation waypoint. Ground actors
    /// stand on the actual solid face, not at the midpoint of an air cell.
    /// Annotated connectors may be traversed without a floor beneath them.</summary>
    public bool TryGetWaypoint(VoxelAddress cell,float radius,out SpatialCoordinate position)
    {
        if(!float.IsFinite(radius)||radius<=0||radius>=.5f)
            throw new ArgumentOutOfRangeException(nameof(radius));
        position=cell.Center;
        if(world.GetKind(cell)!=SegmentTileKind.Open)return false;
        var below=cell.Offset(0,0,-1,world.SegmentSize);
        if(world.IsSolid(below))
        {
            // Small clearance epsilon avoids rounding the foot into the solid voxel.
            position=SpatialCoordinateMath.Translate(cell.Center,world.SegmentSize,0,0,radius-.5+.0001);
            return motion.CanOccupy(position,radius);
        }
        return IsVertical(cell)&&motion.CanOccupy(position,radius);
    }

    private bool IsVertical(VoxelAddress cell)=>world.IsVerticalConnector(cell);

    private double Heuristic(VoxelAddress a,VoxelAddress b)
    {
        var (x,y,z)=SpatialCoordinateMath.RelativeTo(a.Center,b.Center,world.SegmentSize);
        return Math.Abs(x)+Math.Abs(y)+Math.Abs(z);
    }

    private static VoxelAddress[] Reconstruct(Dictionary<VoxelAddress,VoxelAddress> previous,VoxelAddress goal)
    {
        var path=new List<VoxelAddress>{goal};
        while(previous.TryGetValue(goal,out var parent)){path.Add(parent);goal=parent;}
        path.Reverse();
        return path.ToArray();
    }
}
