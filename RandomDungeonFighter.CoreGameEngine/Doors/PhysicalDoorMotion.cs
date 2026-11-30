using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.Monsters;

namespace RandomDungeonFighter.CoreGameEngine.Doors;

/// <summary>Queries prospective panel clearance against the same physical world
/// and actor positions used by movement. Never mutates a door during a query.</summary>
public sealed class PhysicalDoorMotion(WorldVolumeQueries world,CelestialBodyState body)
{
    private int Size=>world.SegmentSize;

    public bool CanRotate(DoorInstance door,float angle,SpatialCoordinate player,float playerRadius)
    {
        var panel=PhysicalDoorPanel.FromDoor(door,Size,angle);
        if(panel.Overlaps(player,playerRadius,Size))return false;
        foreach(var m in body.Monsters.Concat(body.DeadMonsters))
        {
            if(!m.IsActive||!m.UsesPhysicalPosition)continue;
            var radius=m.IsDead?CollisionService.CorpseCollisionRadius:
                m.CollisionRadius>0?Math.Min(m.CollisionRadius,.49f):.35f;
            if(panel.Overlaps(m.Position,radius,Size))return false;
        }
        // Ignore the fixed hinge contact with its jamb; sample the moving
        // panel interior at sub-voxel intervals, including both broad faces.
        var steps=Math.Max(1,door.Width*8);
        for(var i=1;i<=steps;i++)
        {
            var along=door.Width*(i-.5)/steps;
            if(along<PhysicalDoorPanel.HalfThickness)continue;
            foreach(var side in new[]{-PhysicalDoorPanel.HalfThickness,0d,PhysicalDoorPanel.HalfThickness})
            {
                var point=SpatialCoordinateMath.Translate(panel.Hinge,Size,
                    panel.DirectionX*along-panel.DirectionY*side,
                    panel.DirectionY*along+panel.DirectionX*side,.5);
                if(world.IsSolid(point))return false;
            }
        }
        return true;
    }

    public void Advance(float seconds,SpatialCoordinate player,float radius)
        =>body.Doors.UpdatePhysicalSwingAnimations(seconds,(door,angle)=>CanRotate(door,angle,player,radius));
}
