using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.Application.DungeonGen;

/// <summary>Temporary generation exclusion snapshot: existing dungeons must
/// retain a solid face between independently generated passages. Not world state.</summary>
public sealed class PhysicalDungeonIsolation
{
    private readonly HashSet<(long X,long Y,long Z)> _previous;
    public PhysicalDungeonIsolation(CelestialBodyState body)
        =>_previous=body.DugPositions.ToHashSet();

    public bool IsReserved(long x,long y,long z)
    {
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
