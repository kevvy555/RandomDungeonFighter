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
        var nx=Math.Sin(entry.Theta)*Math.Cos(entry.Phi);
        var ny=Math.Sin(entry.Theta)*Math.Sin(entry.Phi);
        var nz=Math.Cos(entry.Theta);
        // Extend a few cells beyond the analytic surface to ensure the tunnel reaches actual void.
        var outside=VoxelAddress.FromPosition(SpatialCoordinateMath.Translate(surface.Center,size,
            4*nx,4*ny,4*nz),size);
        // The generated surface marker is a real waypoint, not merely a
        // direction hint. Route through it before extending to the exterior.
        // A direct line to the extended point can miss a narrow marked mouth.
        if(!body.IsDug(entrance.X,entrance.Y,entrance.Z)||
           !sphere.ContainsVoxel(start.Segment,size,start.X,start.Y,start.Z)||
           sphere.ContainsVoxel(outside.Segment,size,outside.X,outside.Y,outside.Z))
            return false;
        var path=FaceConnectedLine(start,surface,size)
            .Concat(FaceConnectedLine(surface,outside,size).Skip(1));
        var rockCells=new List<VoxelAddress>();
        foreach(var cell in path)
        {
            if(!sphere.ContainsVoxel(cell.Segment,size,cell.X,cell.Y,cell.Z))break;
            if(!allocation.IsSegmentAllocated(cell.Segment))return false;
            rockCells.Add(cell);
        }
        if(rockCells.Count==0)return false;
        foreach(var cell in rockCells)
        {
            var (x,y,z)=cell.ToAbsolute(size);
            // Existing rooms, door metadata and entrance identity are retained.
            // Shafts mark only additional passages (including their vertical transitions).
            if(cell==start)continue;
            // A pre-carved surface marker may be ordinary open space with no
            // connector annotation. Classify that part of the same passage as
            // climbable while retaining existing room, corridor, door and
            // junction identities.
            if(!body.IsDug(x,y,z)||VoxelTypeClassifier.Classify(body,x,y,z)==VoxelTileType.Floor)
                body.SetShaft(x,y,z);
        }
        return true;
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
