using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Sound;
using RandomDungeonFighter.CoreGameEngine.Doors;
using RandomDungeonFighter.CoreGameEngine.Pathfinding;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Monsters;

/// <summary>Per-body navigation over actual supported voxels. Legacy monsters do not travel stairs.</summary>
internal sealed class PhysicalMonsterNavigation(WorldVolumeQueries world,CelestialBodyState body,
    Action<SegmentAddress,SegmentAddress>? segmentChanged=null,Action<PhysicalSoundCue>? sound=null,
    Func<MonsterInstance,Combat.Injuries.StatModifierSet>? injuries=null)
{
    private int Size=>world.SegmentSize;
    internal Combat.Injuries.StatModifierSet Injury(MonsterInstance m)=>injuries?.Invoke(m)??Combat.Injuries.StatModifierSet.None;
    internal static float Radius(MonsterInstance m)=>PhysicalActorCollision.Radius(m.CollisionRadius);
    internal VoxelAddress Cell(SpatialCoordinate p)=>VoxelAddress.FromPosition(p,Size);
    internal Vector3 Difference(SpatialCoordinate a,SpatialCoordinate b)=>PhysicalSight.Difference(a,b,Size);
    internal bool Visible(SpatialCoordinate from,SpatialCoordinate to)=>PhysicalSight.IsClear(world,body.Doors,from,to)&&!PhysicalCorpseStacks.BlocksRay(body,from,to,Size);

    internal VoxelAddress[]? Find(MonsterInstance m,VoxelAddress goal,bool alert)
    {
        var terrain=new TerrainMotionSolver(world,(p,r)=>PhysicalCorpseStacks.BlocksVolume(body,p,r,Size)||body.Doors.AllDoors.Any(d=>d.IsAlive&&
            (!alert||d.IsLocked)&&PhysicalDoorPanel.FromDoor(d,Size).Overlaps(p,r,Size)));
        var path=new PhysicalPathfinder(world,terrain);
        var blocked=PhysicalCorpseStacks.BlockingCells(body,Size).ToHashSet();
        return path.FindPath(Cell(m.Position),goal,Radius(m),true,blocked.Contains);
    }

    internal void RecoverOverlap(MonsterInstance m,SpatialCoordinate player,float radius,double strength)
    {
        var terrain=new TerrainMotionSolver(world,(p,r)=>PhysicalDoorCollision.IsBlocked(body.Doors,p,r,Size));
        var collision=new PhysicalActorCollision(terrain,()=>body,segmentChanged);
        var before=m.Position;
        m.Position=collision.RecoverMonster(m,player,radius,strength);
        if(before.Segment!=m.Position.Segment)segmentChanged?.Invoke(before.Segment,m.Position.Segment);
    }

    internal bool TryMove(MonsterInstance m,VoxelAddress next,SpatialCoordinate player,float playerRadius,float seconds)
    {
        var radius=Radius(m);
        var door=DoorAt(next);
        if(door is { IsAlive:true,IsLocked:false } && (door.State is DoorState.Closed or DoorState.Closing) &&
            (m.Behavior is AiBehavior.Chase or AiBehavior.Search))
        {
            body.Doors.OpenDoor(door.DoorId);
            sound?.Invoke(new(GameSoundId.DoorOpen,next.Center));
        }
        var terrain=new TerrainMotionSolver(world,(p,r)=>PhysicalDoorCollision.IsBlocked(body.Doors,p,r,Size));
        var nav=new PhysicalPathfinder(world,terrain);
        if(!nav.TryGetWaypoint(next,radius,out var target))return false;
        var delta=Difference(target,m.Position);
        var length=delta.Length();
        if(length<=.015f)return true;
        var angle=MathF.Atan2(delta.X,-delta.Y);
        m.FacingAngle=MonsterAI.LerpAngle(m.FacingAngle,angle,MonsterAI.TurnSpeedRadiansPerSec*seconds);
        var injury=Injury(m);
        if(injury.SpecialEffects.Contains("CannotWalk"))return false;
        var speed=m.SpeedTilesPerSecond*(float)(m.BloodSpeedMultiplier*injury.SpeedMultiplier)*(m.Tier==SimulationTier.Reduced?.5f:1);
        var collision=new PhysicalActorCollision(terrain,()=>body,segmentChanged);
        var before=m.Position;
        m.Position=collision.MoveMonster(m,delta/length*Math.Min(length,speed*seconds),player,playerRadius);
        if(before.Segment!=m.Position.Segment)segmentChanged?.Invoke(before.Segment,m.Position.Segment);
        var travelled=Difference(m.Position,before).Length();
        if(travelled>.00001f)
        {
            m.StaminaCurrent=Math.Max(0,m.StaminaCurrent-MonsterAI.MovementStaminaDrain*seconds);
            m.FootstepAccum+=travelled;
        }
        else m.FootstepAccum=0;
        return Difference(target,m.Position).LengthSquared()<.015f*.015f;
    }

    internal bool TryAttackDoor(MonsterInstance m,SpatialCoordinate target)
    {
        if(m.AttackCooldownRemaining>0||m.StaminaCurrent<MonsterAI.AttackStaminaCost)return false;
        var from=m.Position;
        var targetDelta=Difference(target,from);
        foreach(var door in body.Doors.AllDoors.Where(d=>d.IsAlive&&d.IsLocked))
        {
            var center=VoxelAddress.FromAbsolute(door.AbsX,door.AbsY,door.AbsZ,Size).Center;
            var delta=Difference(center,from);
            if(delta.LengthSquared()>m.AttackRange*m.AttackRange||Vector3.Dot(delta,targetDelta)<=0||
                (!PhysicalSight.IsClear(world,body.Doors,from,center,door)||PhysicalCorpseStacks.BlocksRay(body,from,center,Size)))continue;
            m.FacingAngle=MathF.Atan2(delta.X,-delta.Y);
            sound?.Invoke(new(GameSoundId.MonsterSwing,from));
            door.ApplyDamage(Math.Max(m.Strength,1)*m.BloodStrengthMultiplier*Injury(m).StrengthMultiplier);
            sound?.Invoke(new(GameSoundId.WeaponHit,center));
            if(!door.IsAlive)body.Doors.DestroyDoor(door.DoorId,body);
            m.StaminaCurrent-=MonsterAI.AttackStaminaCost;
            m.AttackCooldownRemaining=m.AttackCooldownDuration;
            m.SwingTimer=m.SwingDuration=.25f;
            return true;
        }
        return false;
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
