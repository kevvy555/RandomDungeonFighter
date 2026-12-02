using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Doors;

public static class PhysicalDoorCollision
{
    public static bool IsBlocked(DoorManager doors,SpatialCoordinate position,Vector3 halfExtents,int size)
        =>doors.AllDoors.Any(door=>door.IsAlive&&PhysicalDoorPanel.FromDoor(door,size).Overlaps(position,halfExtents,size));

    public static bool IsBlocked(DoorManager doors,SpatialCoordinate position,float radius,int size)
    {
        foreach(var door in doors.AllDoors)
            if(door.IsAlive && PhysicalDoorPanel.FromDoor(door,size).Overlaps(position,radius,size))
                return true;
        return false;
    }
}
