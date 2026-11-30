using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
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

    public DoorInstance? FindPushContact(SpatialCoordinate player,Vector2 direction,float distance,float radius)
    {
        if(distance<=0||direction.LengthSquared()<.00001f)return null;
        var step=Vector2.Normalize(direction)*Math.Min(distance,.2f);
        var probe=new TerrainMotionSolver(world).Sweep(player,new Vector3(step.X,step.Y,0),radius,false);
        if(probe==player)return null;
        return body.Doors.AllDoors.Where(d=>d.IsAlive&&
            PhysicalDoorPanel.FromDoor(d,Size).Overlaps(probe,radius,Size))
            .OrderBy(d=>d.DoorId.Value).FirstOrDefault();
    }

    public bool TryPush(DoorInstance door,SpatialCoordinate player,float radius,float distance)
    {
        if(!door.IsAlive||door.IsLocked||door.IsClickOpening||distance<=0)return false;
        if(door.CurrentAngleDegrees<.5f)
        {
            var face=DoorSwingCalculator.IsPlayerOnFaceSide(door,player,Size);
            if(!door.IsTwoWaySwing&&!face)return false;
            // Keep paired leaf orientations stable; each leaf has its own hinge.
            if(door.IsTwoWaySwing&&!door.IsDoubleLeaf)
                door.SwingDirection=face?DoorSwingDirection.Left:DoorSwingDirection.Right;
        }
        var before=door.CurrentAngleDegrees;
        var increment=DoorSwingCalculator.PushDistanceToAngle(distance,door.MaxSwingDegrees);
        return body.Doors.PushPhysicalDoor(door.DoorId,before+increment,
            (leaf,angle)=>CanRotate(leaf,angle,player,radius))>before;
    }

    public void Advance(float seconds,SpatialCoordinate player,float radius)
        =>body.Doors.UpdatePhysicalSwingAnimations(seconds,(door,angle)=>CanRotate(door,angle,player,radius));
}
