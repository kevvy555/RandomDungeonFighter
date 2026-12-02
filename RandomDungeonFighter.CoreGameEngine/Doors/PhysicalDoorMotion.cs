using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.Monsters;

namespace RandomDungeonFighter.CoreGameEngine.Doors;

/// <summary>Queries prospective panel clearance against the same physical world
/// and actor positions used by movement. Never mutates a door during a query.</summary>
public sealed class PhysicalDoorMotion(WorldVolumeQueries world,CelestialBodyState body,
    Func<MonsterInstance,PhysicalClearanceShape>? resolveShape=null)
{
    private int Size=>world.SegmentSize;

    public bool CanRotate(DoorInstance door,float angle,SpatialCoordinate player,float playerRadius)
        =>CanRotate(door,angle,player,new PhysicalClearanceShape(playerRadius));

    public bool CanRotate(DoorInstance door,float angle,SpatialCoordinate player,PhysicalClearanceShape shape)
    {
        var panel=PhysicalDoorPanel.FromDoor(door,Size,angle);
        if(shape.Overlaps(panel,player,Size))return false;
        foreach(var m in body.Monsters.Concat(body.DeadMonsters))
        {
            if(!m.IsActive||!m.UsesPhysicalPosition)continue;
            var actorShape=m.IsDead?new PhysicalClearanceShape(CollisionService.CorpseCollisionRadius):
                resolveShape?.Invoke(m)??new PhysicalClearanceShape(PhysicalActorCollision.Radius(m.CollisionRadius));
            if(actorShape.Overlaps(panel,m.Position,Size))return false;
        }
        // Ignore the fixed hinge contact with its jamb; sample the moving
        // panel interior at sub-voxel intervals, including both broad faces.
        var steps=Math.Max(1,door.Width*8);
        for(var i=1;i<=steps;i++)
        {
            var along=door.Width*(i-.5)/steps;
            if(along<PhysicalDoorPanel.HalfThickness)continue;
            for(var sideIndex=-1;sideIndex<=1;sideIndex++)
            {
                var side=sideIndex*PhysicalDoorPanel.HalfThickness;
                var point=SpatialCoordinateMath.Translate(panel.Hinge,Size,
                    panel.DirectionX*along-panel.DirectionY*side,
                    panel.DirectionY*along+panel.DirectionX*side,.5);
                if(world.IsSolid(point))return false;
            }
        }
        return true;
    }

    public DoorInstance? FindPushContact(SpatialCoordinate player,Vector2 direction,float distance,float radius)
        =>FindPushContact(player,direction,distance,new PhysicalClearanceShape(radius));

    public DoorInstance? FindPushContact(SpatialCoordinate player,Vector2 direction,float distance,PhysicalClearanceShape shape)
    {
        if(distance<=0||direction.LengthSquared()<.00001f)return null;
        var step=Vector2.Normalize(direction)*Math.Min(distance,.2f);
        var probe=shape.Sweep(new TerrainMotionSolver(world),player,new Vector3(step.X,step.Y,0),false);
        if(probe==player)return null;
        return body.Doors.AllDoors.Where(d=>d.IsAlive&&
            shape.Overlaps(PhysicalDoorPanel.FromDoor(d,Size),probe,Size))
            .OrderBy(d=>d.DoorId.Value).FirstOrDefault();
    }

    public bool TryPush(DoorInstance door,SpatialCoordinate player,float radius,float distance)
        =>TryPush(door,player,new PhysicalClearanceShape(radius),distance);

    public bool TryPush(DoorInstance door,SpatialCoordinate player,PhysicalClearanceShape shape,float distance)
    {
        if(!door.IsAlive||door.IsLocked||door.IsClickOpening||distance<=0)return false;
        if(door.CurrentAngleDegrees<.5f)
        {
            var face=DoorSwingCalculator.IsPlayerOnFaceSide(door,player,Size);
            if(!door.IsTwoWaySwing&&!face)return false;
            if(door.IsTwoWaySwing)
                body.Doors.SetPhysicalSwingSide(door,face?DoorSwingDirection.Left:DoorSwingDirection.Right);
        }
        var before=door.CurrentAngleDegrees;
        var increment=DoorSwingCalculator.PushDistanceToAngle(distance,door.MaxSwingDegrees);
        return body.Doors.PushPhysicalDoor(door.DoorId,before+increment,
            (leaf,angle)=>CanRotate(leaf,angle,player,shape))>before;
    }

    public void Advance(float seconds,SpatialCoordinate player,float radius)
        =>Advance(seconds,player,new PhysicalClearanceShape(radius));

    public void Advance(float seconds,SpatialCoordinate player,PhysicalClearanceShape shape)
        =>body.Doors.UpdatePhysicalSwingAnimations(seconds,(door,angle)=>CanRotate(door,angle,player,shape));
}
