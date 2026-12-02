using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Sound;
using RandomDungeonFighter.CoreGameEngine.Doors;
using RandomDungeonFighter.CoreGameEngine.Pathfinding;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Monsters;

/// <summary>Per-body navigation over actual supported voxels. Legacy monsters do not travel stairs.</summary>
internal sealed class PhysicalMonsterNavigation(WorldVolumeQueries world,CelestialBodyState body,
    Action<SegmentAddress,SegmentAddress>? segmentChanged=null,Action<PhysicalSoundCue>? sound=null,
    Func<MonsterInstance,Combat.Injuries.StatModifierSet>? injuries=null,
    Func<MonsterInstance,PhysicalClearanceShape>? resolveShape=null,PhysicalAnatomyCalibration? calibration=null)
{
    private int Size=>world.SegmentSize;
    internal Combat.Injuries.StatModifierSet Injury(MonsterInstance m)=>injuries?.Invoke(m)??Combat.Injuries.StatModifierSet.None;
    internal static float Radius(MonsterInstance m)=>PhysicalActorCollision.Radius(m.CollisionRadius);
    private PhysicalClearanceShape Shape(MonsterInstance m)=>resolveShape?.Invoke(m)??new PhysicalClearanceShape(Radius(m));
    internal VoxelAddress Cell(SpatialCoordinate p)=>VoxelAddress.FromPosition(p,Size);
    internal Vector3 Difference(SpatialCoordinate a,SpatialCoordinate b)=>PhysicalSight.Difference(a,b,Size);
    internal bool Visible(SpatialCoordinate from,SpatialCoordinate to)=>PhysicalSight.IsClear(world,body.Doors,from,to)&&!PhysicalCorpseStacks.BlocksRay(body,from,to,Size);

    internal bool CanSee(MonsterInstance m,SpatialCoordinate player)
    {
        var delta=Difference(player,m.Position);
        var awareness=(float)Math.Clamp(Injury(m).AwarenessMultiplier,0,1);
        var range=m.VisionRange*awareness;
        return awareness>0&&delta.LengthSquared()<=range*range&&
            Math.Abs(MonsterAI.NormalizeAngle(MathF.Atan2(delta.X,-delta.Y)-m.FacingAngle))<=m.VisionArcDegrees*MathF.PI/360&&
            Visible(m.Position,player);
    }

    internal bool AllyBlocks(MonsterInstance m,SpatialCoordinate target)
    {
        var delta=Difference(target,m.Position);var length=delta.Length();
        if(length<.01f)return false;
        var direction=delta/length;
        foreach(var ally in body.Monsters)
        {
            if(ally==m||!ally.UsesPhysicalPosition||!ally.IsActive||ally.IsDead||
                ally.State!=MonsterState.Alive||ally.DungeonIndex!=m.DungeonIndex||ally.DepthLevel!=m.DepthLevel)continue;
            var offset=Difference(ally.Position,m.Position);
            var projection=Vector3.Dot(offset,direction);
            if(projection<.3f||projection>length-.3f)continue;
            if((offset-direction*projection).LengthSquared()<.64f)return true;
        }
        return false;
    }

    internal VoxelAddress[]? CorridorWander(MonsterInstance m,Random rng)
    {
        var current=Cell(m.Position);
        var terrain=new TerrainMotionSolver(world,(p,r)=>PhysicalCorpseStacks.BlocksVolume(body,p,r,Size)||
            PhysicalDoorCollision.IsBlocked(body.Doors,p,r,Size),(p,half)=>PhysicalCorpseStacks.BlocksVolume(body,p,half,Size)||
            PhysicalDoorCollision.IsBlocked(body.Doors,p,half,Size));
        var path=new PhysicalPathfinder(world,terrain);
        var candidates=new[]{Offset(current,1,0),Offset(current,-1,0),Offset(current,0,1),Offset(current,0,-1)}
            .Where(next=>path.IsValidLink(current,next,Shape(m),true)).ToArray();
        return candidates.Length==0?null:new[]{current,candidates[rng.Next(candidates.Length)]};
    }

    internal VoxelAddress[]? Find(MonsterInstance m,VoxelAddress goal,bool alert)
    {
        var terrain=new TerrainMotionSolver(world,(p,r)=>PhysicalCorpseStacks.BlocksVolume(body,p,r,Size)||body.Doors.AllDoors.Any(d=>d.IsAlive&&
            (!alert||d.IsLocked)&&PhysicalDoorPanel.FromDoor(d,Size).Overlaps(p,r,Size)),
            (p,half)=>PhysicalCorpseStacks.BlocksVolume(body,p,half,Size)||body.Doors.AllDoors.Any(d=>d.IsAlive&&
            (!alert||d.IsLocked)&&PhysicalDoorPanel.FromDoor(d,Size).Overlaps(p,half,Size)));
        var path=new PhysicalPathfinder(world,terrain);
        var blocked=PhysicalCorpseStacks.BlockingCells(body,Size).ToHashSet();
        var start=Cell(m.Position);
        if(start.Segment.SegZ!=goal.Segment.SegZ||start.Z!=goal.Z)return null;
        return path.FindPath(start,goal,Shape(m),true,blocked.Contains);
    }

    internal void RecoverOverlap(MonsterInstance m,SpatialCoordinate player,float radius,double strength)
        =>RecoverOverlap(m,player,new PhysicalClearanceShape(radius),strength);

    internal void RecoverOverlap(MonsterInstance m,SpatialCoordinate player,PhysicalClearanceShape playerShape,double strength)
    {
        var terrain=new TerrainMotionSolver(world,(p,r)=>PhysicalDoorCollision.IsBlocked(body.Doors,p,r,Size),
            (p,half)=>PhysicalDoorCollision.IsBlocked(body.Doors,p,half,Size));
        var collision=new PhysicalActorCollision(terrain,()=>body,segmentChanged,Shape,calibration);
        var before=m.Position;
        m.Position=collision.RecoverMonster(m,player,playerShape,strength);
        if(before.Segment!=m.Position.Segment)segmentChanged?.Invoke(before.Segment,m.Position.Segment);
    }

    internal bool TryMove(MonsterInstance m,VoxelAddress next,SpatialCoordinate player,float playerRadius,float seconds)
        =>TryMove(m,next,player,new PhysicalClearanceShape(playerRadius),seconds);

    internal bool TryMove(MonsterInstance m,VoxelAddress next,SpatialCoordinate player,PhysicalClearanceShape playerShape,float seconds)
    {
        var shape=Shape(m);
        var current=Cell(m.Position);
        if(current.Segment.SegZ!=next.Segment.SegZ||current.Z!=next.Z||world.IsVerticalConnector(next))return false;
        var door=DoorAt(next);
        if(door is {IsAlive:true,IsLocked:true}&&(m.Behavior is AiBehavior.Chase or AiBehavior.Search))
        {
            TryAttackDoor(m,next.Center,door);return false;
        }
        if(door is { IsAlive:true,IsLocked:false } && (door.State is DoorState.Closed or DoorState.Closing) &&
            (m.Behavior is AiBehavior.Chase or AiBehavior.Search))
        {
            body.Doors.OpenDoor(door.DoorId);
            sound?.Invoke(new(GameSoundId.DoorOpen,next.Center));
        }
        var terrain=MovementTerrain();
        var nav=new PhysicalPathfinder(world,terrain);
        if(!nav.TryGetWaypoint(next,shape,out var target))return false;
        return MoveToward(m,target,player,playerShape,seconds,terrain);
    }

    internal bool TryDirectChase(MonsterInstance m,SpatialCoordinate target,SpatialCoordinate player,float radius,float seconds)
        =>TryDirectChase(m,target,player,new PhysicalClearanceShape(radius),seconds);

    internal bool TryDirectChase(MonsterInstance m,SpatialCoordinate target,SpatialCoordinate player,PhysicalClearanceShape playerShape,float seconds)
    {
        var shape=Shape(m);
        var terrain=MovementTerrain();
        var path=new PhysicalPathfinder(world,terrain);
        var cell=Cell(target);var start=Cell(m.Position);
        if(cell.Segment.SegZ!=start.Segment.SegZ||cell.Z!=start.Z||!path.TryGetWaypoint(cell,shape,out var waypoint))return false;
        // The direct fallback must not approach a target across an invalid connector or wall.
        // Replanning owns navigation around an obstruction.
        var delta=Difference(waypoint,m.Position);
        if(delta.LengthSquared()>0 && Difference(shape.Sweep(terrain,m.Position,delta,false),waypoint).LengthSquared()>.000001f)
            return false;
        return MoveToward(m,waypoint,player,playerShape,seconds,terrain);
    }

    private TerrainMotionSolver MovementTerrain()=>new(world,
        (p,r)=>PhysicalDoorCollision.IsBlocked(body.Doors,p,r,Size)||world.IsVerticalConnector(Cell(p)),
        (p,half)=>PhysicalDoorCollision.IsBlocked(body.Doors,p,half,Size)||world.IsVerticalConnector(Cell(p)));

    private bool MoveToward(MonsterInstance m,SpatialCoordinate target,SpatialCoordinate player,PhysicalClearanceShape playerShape,float seconds,TerrainMotionSolver terrain)
    {
        var delta=Difference(target,m.Position);
        var length=delta.Length();
        if(length*length<MonsterAI.WaypointReachedSq)return true;
        var angle=MathF.Atan2(delta.X,-delta.Y);
        m.FacingAngle=MonsterAI.LerpAngle(m.FacingAngle,angle,MonsterAI.TurnSpeedRadiansPerSec*seconds);
        var injury=Injury(m);
        if(injury.SpecialEffects.Contains("CannotWalk"))return false;
        var speed=m.SpeedTilesPerSecond*(float)(m.BloodSpeedMultiplier*injury.SpeedMultiplier)*(m.Tier==SimulationTier.Reduced?.5f:1);
        if(!float.IsFinite(speed)||speed<=0||seconds<=0)return false;
        var collision=new PhysicalActorCollision(terrain,()=>body,segmentChanged,Shape,calibration);
        var before=m.Position;
        m.Position=collision.MoveMonster(m,delta/length*Math.Min(length,speed*seconds),player,playerShape);
        if(before.Segment!=m.Position.Segment)segmentChanged?.Invoke(before.Segment,m.Position.Segment);
        var travelled=Difference(m.Position,before).Length();
        if(travelled>.00001f)
        {
            m.StaminaCurrent=Math.Max(0,m.StaminaCurrent-MonsterAI.MovementStaminaDrain*seconds);
            m.FootstepAccum+=travelled;
        }
        else m.FootstepAccum=0;
        return Difference(target,m.Position).LengthSquared()<MonsterAI.WaypointReachedSq;
    }

    internal bool TryAttackDoor(MonsterInstance m,SpatialCoordinate target,DoorInstance? intended=null)
    {
        if(m.SwingTimer>0||m.AttackCooldownRemaining>0||m.StaminaCurrent<MonsterAI.AttackStaminaCost)return false;
        var from=m.Position;
        var targetDelta=Difference(target,from);
        var length=targetDelta.Length();
        if(length<=.0001f)return false;
        var first=intended is null?PhysicalSight.FirstDoor(world,body.Doors,from,targetDelta,length)?.Door:null;
        // A fallback strike must obstruct the remembered target, not merely
        // happen to be somewhere in the forward half-plane.
        var door=intended??first;
        if(door is not {IsAlive:true,IsLocked:true})return false;
        var center=VoxelAddress.FromAbsolute(door.AbsX,door.AbsY,door.AbsZ,Size).Center;
        var delta=Difference(center,from);
        if(delta.LengthSquared()>m.AttackRange*m.AttackRange||Vector3.Dot(delta,targetDelta)<=0||AllyBlocks(m,center)||
            (!PhysicalSight.IsClear(world,body.Doors,from,center,door)||PhysicalCorpseStacks.BlocksRay(body,from,center,Size)))return false;
        m.FacingAngle=MathF.Atan2(delta.X,-delta.Y);
        sound?.Invoke(new(GameSoundId.MonsterSwing,from));
        door.ApplyDamage(Math.Max(m.Strength,1)*m.BloodStrengthMultiplier*Injury(m).StrengthMultiplier);
        sound?.Invoke(new(GameSoundId.WeaponHit,center));
        if(!door.IsAlive)body.Doors.DestroyDoor(door.DoorId,body);
        m.StaminaCurrent-=MonsterAI.AttackStaminaCost;
        m.AttackCooldownRemaining=m.AttackCooldownDuration;
        // Door damage is immediate in the original AI; do not create a second accepted swing or orphan timer.
        return true;
    }

    private DoorInstance? DoorAt(VoxelAddress cell)
    {
        var (x,y,z)=cell.ToAbsolute(Size);
        return body.Doors.GetDoorAt(x,y,z);
    }

    internal VoxelAddress Origin(MonsterInstance m)
    {
        var (_,_,z)=Cell(m.Position).ToAbsolute(Size);
        return VoxelAddress.FromAbsolute((long)Math.Floor(m.OriginRoomCenterX),
            (long)Math.Floor(m.OriginRoomCenterY),z,Size);
    }

    internal VoxelAddress Offset(VoxelAddress c,int x,int y)=>c.Offset(x,y,0,Size);
}
