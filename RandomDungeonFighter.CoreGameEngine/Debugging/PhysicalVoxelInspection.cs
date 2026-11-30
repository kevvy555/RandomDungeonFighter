using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Debugging;

/// <summary>Read-only horizontal slice of resident physical voxels. No generation,
/// residency acquisition, movement or simulation state changes.</summary>
public static class PhysicalVoxelInspection
{
    public static string Read(SpatialCoordinate position,int size,int zOffset,int radius,
        Func<SegmentAddress,ISegmentVolume?> resident)
    {
        ArgumentNullException.ThrowIfNull(resident);
        if(radius is < 0 or > 16||zOffset is < -32 or > 32)
            throw new ArgumentOutOfRangeException(nameof(radius));
        var center=VoxelAddress.FromPosition(position,size);
        var text=new System.Text.StringBuilder();
        for(var y=-radius;y<=radius;y++)
        {
            for(var x=-radius;x<=radius;x++)
            {
                var cell=center.Offset(x,y,zOffset,size);
                var volume=resident(cell.Segment);
                if(volume is null){text.Append('?');continue;}
                if(x==0&&y==0&&zOffset==0){text.Append('@');continue;}
                text.Append(volume.GetKind(cell.X,cell.Y,cell.Z) switch
                {
                    SegmentTileKind.Rock=>'#',SegmentTileKind.Open=>'.',_=>' '
                });
            }
            text.AppendLine();
        }
        return text.ToString();
    }
}
