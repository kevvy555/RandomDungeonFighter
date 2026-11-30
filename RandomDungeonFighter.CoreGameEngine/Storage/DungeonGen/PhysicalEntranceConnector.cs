using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.Application.DungeonGen;

/// <summary>Connects a generated entrance to the outside using face-connected cells.
/// All candidate cells are validated before mutation, so allocation failure leaves no partial tunnel.</summary>
public static class PhysicalEntranceConnector
{
    public static bool TryConnect(SphereRegionShape sphere,int size,CelestialBodyState body,
        SegmentAllocation allocation,int dungeonIndex)
    {
        if(body.GetDungeonEntrance(dungeonIndex) is not { } entrance)return false;
        var entries=body.SurfaceEntryPositions.Where(e=>e.DungeonIndex==dungeonIndex).ToArray();
        if(entries.Length==0)return false;
        var entry=entries[0];
        var start=VoxelAddress.FromAbsolute(entrance.X,entrance.Y,entrance.Z,size);
        var surface=VoxelAddress.FromAbsolute(entry.AbsX,entry.AbsY,entry.AbsZ,size);
        if(!body.IsDug(entrance.X,entrance.Y,entrance.Z)||
           !TryPlan(sphere,size,allocation,start,surface,entry.Theta,entry.Phi,out var rockCells))
            return false;
        Carve(body,rockCells,size);
        return true;
    }

    // The generation pipeline publishes the exact validated mouth, so it
    // must carve that same plan instead of recomputing a line to a new marker.
    internal static void Carve(CelestialBodyState body,IReadOnlyList<VoxelAddress> rockCells,int size)
    {
        foreach(var cell in rockCells)
        {
            var (x,y,z)=cell.ToAbsolute(size);
            // Existing rooms, door metadata and entrance identity are retained.
            // Shafts mark only additional passages (including their vertical transitions).
            if(cell==rockCells[0])continue;
            // A pre-carved surface marker may be ordinary open space with no
            // connector annotation. Classify that part of the same passage as
            // climbable while retaining existing room, corridor, door and
            // junction identities.
            if(!body.IsDug(x,y,z)||VoxelTypeClassifier.Classify(body,x,y,z)==VoxelTileType.Floor)
                body.SetShaft(x,y,z);
        }
    }

    /// <summary>Check the same route before committing the entrance junction.
    /// No voxel or layout mutation occurs here.</summary>
    public static bool TryPlan(SphereRegionShape sphere,int size,SegmentAllocation allocation,
        VoxelAddress start,VoxelAddress surface,double theta,double phi,out IReadOnlyList<VoxelAddress> rockCells)
        =>TryPlan(sphere,size,allocation,start,surface,theta,phi,out rockCells,out _);

    public static bool TryPlan(SphereRegionShape sphere,int size,SegmentAllocation allocation,
        VoxelAddress start,VoxelAddress surface,double theta,double phi,
        out IReadOnlyList<VoxelAddress> rockCells,out VoxelAddress exterior)
    {
        rockCells=Array.Empty<VoxelAddress>();
        exterior=default;
        if(!double.IsFinite(theta)||!double.IsFinite(phi)||
           !sphere.ContainsVoxel(start.Segment,size,start.X,start.Y,start.Z))return false;
        var nx=Math.Sin(theta)*Math.Cos(phi);
        var ny=Math.Sin(theta)*Math.Sin(phi);
        var nz=Math.Cos(theta);
        var outside=VoxelAddress.FromPosition(SpatialCoordinateMath.Translate(surface.Center,size,
            4*nx,4*ny,4*nz),size);
        if(sphere.ContainsVoxel(outside.Segment,size,outside.X,outside.Y,outside.Z))return false;
        var path=FaceConnectedLine(start,surface,size)
            .Concat(FaceConnectedLine(surface,outside,size).Skip(1));
        var candidate=new List<VoxelAddress>();
        foreach(var cell in path)
        {
            if(!sphere.ContainsVoxel(cell.Segment,size,cell.X,cell.Y,cell.Z))
            {
                rockCells=candidate;
                exterior=cell;
                return candidate.Count>0;
            }
            if(!allocation.IsSegmentAllocated(cell.Segment))return false;
            candidate.Add(cell);
        }
        return false;
    }

    public static IReadOnlyList<VoxelAddress> FaceConnectedLine(VoxelAddress start,VoxelAddress end,int size)
    {
        var delta=SpatialCoordinateMath.RelativeTo(end.Center,start.Center,size);
        var nx=checked((int)Math.Abs(delta.X));var ny=checked((int)Math.Abs(delta.Y));var nz=checked((int)Math.Abs(delta.Z));
        if((long)nx+ny+nz>100000)throw new ArgumentOutOfRangeException(nameof(end));
        var result=new List<VoxelAddress>{start};
        int x=0,y=0,z=0;
        var current=start;
        while(x<nx||y<ny||z<nz)
        {
            var tx=x<nx?(x+.5)/nx:double.PositiveInfinity;
            var ty=y<ny?(y+.5)/ny:double.PositiveInfinity;
            var tz=z<nz?(z+.5)/nz:double.PositiveInfinity;
            if(tx<=ty&&tx<=tz){current=current.Offset(Math.Sign(delta.X),0,0,size);x++;}
            else if(ty<=tz){current=current.Offset(0,Math.Sign(delta.Y),0,size);y++;}
            else{current=current.Offset(0,0,Math.Sign(delta.Z),size);z++;}
            result.Add(current);
        }
        return result;
    }
}
