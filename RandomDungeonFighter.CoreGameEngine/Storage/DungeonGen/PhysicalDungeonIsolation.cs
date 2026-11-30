using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.Application.DungeonGen;

/// <summary>Temporary generation exclusion snapshot: existing dungeons must
/// retain a solid face between independently generated passages. Not world state.</summary>
public sealed class PhysicalDungeonIsolation
{
    private readonly HashSet<(long X,long Y,long Z)> _previous;
    private readonly HashSet<(long X,long Y,long Z)> _entranceRoute=new();

    /// <summary>Reserve the accepted shaft before generation expands into it.
    /// The already-carved entrance pad may retain its own junction identity.
    /// Also reserve the floor directly above the shaft from new ordinary structures.</summary>
    public void ReserveEntrance(IReadOnlyList<VoxelAddress> route,int size,CelestialBodyState body)
    {
        foreach(var cell in route)
        {
            var (x,y,z)=cell.ToAbsolute(size);
            if(body.IsDug(x,y,z))continue;
            _entranceRoute.Add((x,y,z));
            if(z<long.MaxValue&&!body.IsDug(x,y,z+1))_entranceRoute.Add((x,y,z+1));
        }
    }
    public PhysicalDungeonIsolation(CelestialBodyState body)
        =>_previous=body.DugPositions.ToHashSet();

    public bool IsReserved(long x,long y,long z)
    {
        if(_entranceRoute.Contains((x,y,z)))return true;
        if(_previous.Count==0)return false;
        return _previous.Contains((x,y,z))||
            x>long.MinValue&&_previous.Contains((x-1,y,z))||
            x<long.MaxValue&&_previous.Contains((x+1,y,z))||
            y>long.MinValue&&_previous.Contains((x,y-1,z))||
            y<long.MaxValue&&_previous.Contains((x,y+1,z))||
            z>long.MinValue&&_previous.Contains((x,y,z-1))||
            z<long.MaxValue&&_previous.Contains((x,y,z+1));
    }
}
