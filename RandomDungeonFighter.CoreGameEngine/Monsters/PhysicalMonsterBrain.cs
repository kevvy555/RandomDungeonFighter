using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Monsters;

/// <summary>Spatial adaptation of MonsterAI's established states and cadence.
/// Paths and remembered targets are canonical coordinates, not planar projections.</summary>
internal sealed class PhysicalMonsterBrain
{
    internal SpatialCoordinate? LastKnown {get;private set;}
    private VoxelAddress[]? _path;
    private int _next;
    private float _repath,_wander,_blockedTime;

    internal PhysicalBrainSave Capture(Guid actorId)=>new()
    {
        ActorId=actorId,LastKnown=LastKnown,Path=_path?.ToArray(),Next=_next,
        Repath=_repath,Wander=_wander,BlockedTime=_blockedTime
    };

    internal static PhysicalMonsterBrain Restore(PhysicalBrainSave state)=>new()
    {
        LastKnown=state.LastKnown,_path=state.Path?.ToArray(),_next=state.Next,
        _repath=state.Repath,_wander=state.Wander,_blockedTime=state.BlockedTime
    };

    internal void Decide(MonsterInstance m,PhysicalMonsterNavigation nav,SpatialCoordinate player,float dt,Random rng)
    {
        if(m.State!=MonsterState.Alive||m.IsDead||!m.IsActive||m.Tier==SimulationTier.Dormant||m.Behavior==AiBehavior.Dead)return;
        var delta=nav.Difference(player,m.Position);
        var distance=delta.LengthSquared();
        var hit=m.WasRecentlyHit;
        var reactive=hit&&(m.Behavior is AiBehavior.Idle or AiBehavior.Wander);
        if(reactive&&delta.X*delta.X+delta.Y*delta.Y>.01f)
            m.FacingAngle=MathF.Atan2(delta.X,-delta.Y);
        var see=nav.CanSee(m,player);
        var low=m.StaminaCurrent<m.StaminaMax*MonsterAI.StaminaLowRatio;
        var recovered=m.StaminaCurrent>=m.StaminaMax*MonsterAI.StaminaRecoveryRatio;
        var previous=m.Behavior;
        switch(previous)
        {
            case AiBehavior.Idle:
            case AiBehavior.Wander:
                if(hit)
                {
                    m.WasRecentlyHit=false;LastKnown=player;
                    Enter(m,see?AiBehavior.Chase:AiBehavior.Search);
                }
                else if(see)Enter(m,AiBehavior.Chase);
                else ChoosePath(m,nav,dt,rng);
                break;
            case AiBehavior.Investigate:
                // Legacy stub: timeout or reacquisition only, no invented search route.
                if(see)Enter(m,AiBehavior.Chase);
                else if((m.StateTimer-=dt)<=0)Return(m);
                break;
            case AiBehavior.Chase:
                if(see)
                {
                    LastKnown=player;m.StateTimer=MonsterAI.ChaseTimeout;
                    if(distance<=m.AttackRange*m.AttackRange)Enter(m,AiBehavior.Attack);
                }
                else if((m.StateTimer-=dt)<=0)Enter(m,AiBehavior.Search);
                if(low)Enter(m,AiBehavior.CombatRecovery);
                break;
            case AiBehavior.Attack:
                if(!see)Enter(m,AiBehavior.Chase);
                else
                {
                    LastKnown=player;
                    if(distance>m.AttackRange*m.AttackRange)Enter(m,AiBehavior.Chase);
                    if(low)Enter(m,AiBehavior.CombatRecovery);
                }
                break;
            case AiBehavior.CombatRecovery:
                if(hit||recovered)
                {
                    m.WasRecentlyHit=false;
                    Enter(m,see?AiBehavior.Chase:AiBehavior.Search);
                }
                else if(see)LastKnown=player;
                break;
            case AiBehavior.Search:
                if(see)
                {
                    LastKnown=player;
                    if(recovered)Enter(m,AiBehavior.Chase);
                }
                else if((m.StateTimer-=dt)<=0)Return(m);
                else ChoosePath(m,nav,dt,rng);
                break;
            case AiBehavior.Return:
                if(see)Enter(m,AiBehavior.Chase);
                else if(nav.Difference(nav.Origin(m).Center,m.Position).LengthSquared()<4)
                {Enter(m,AiBehavior.Idle);_wander=MonsterAI.WanderInterval;}
                break;
        }
        if(m.Behavior==AiBehavior.Chase)
        {
            if(see){LastKnown=player;m.EverActivated=true;}
            ChoosePath(m,nav,dt,rng);
        }
        else if(m.Behavior==AiBehavior.CombatRecovery&&!HasPath)Retreat(m,nav,player);
        else if(m.Behavior==AiBehavior.Return&&!HasPath)ChoosePath(m,nav,dt,rng);
    }

    private void Return(MonsterInstance m)=>Enter(m,m.IsCorridorSpawn?AiBehavior.Wander:AiBehavior.Return);

    private bool HasPath=>_path is not null&&_next<_path.Length;
    private void Enter(MonsterInstance m,AiBehavior behavior)
    {
        if(m.Behavior==behavior)return;
        m.Behavior=behavior;_path=null;_next=0;_repath=0;_blockedTime=0;
        if(behavior==AiBehavior.Chase){m.StateTimer=MonsterAI.ChaseTimeout;m.EverActivated=true;}
        if(behavior==AiBehavior.Search)m.StateTimer=MonsterAI.SearchDuration;
    }

    private void ChoosePath(MonsterInstance m,PhysicalMonsterNavigation nav,float dt,Random rng)
    {
        _repath-=dt;_wander-=dt;
        switch(m.Behavior)
        {
            case AiBehavior.Chase:
                if(_repath<=0&&LastKnown is { } target)
                {
                    _repath=MonsterAI.RepathInterval;SetPath(m,nav,nav.Cell(target),true);
                }
                break;
            case AiBehavior.Search:
                if(_wander<=0&&LastKnown is { } last)
                {
                    _wander=MonsterAI.WanderInterval*.5f;
                    SetPath(m,nav,nav.Offset(nav.Cell(last),rng.Next(-3,4),rng.Next(-3,4)),true);
                }
                break;
            case AiBehavior.Return:
                if(nav.Difference(nav.Origin(m).Center,m.Position).LengthSquared()<4)Enter(m,AiBehavior.Idle);
                else if(!HasPath&&_repath<=0){_repath=MonsterAI.RepathInterval;SetPath(m,nav,nav.Origin(m),false);}
                break;
            case AiBehavior.Idle:
                if(_wander>0)break;
                var roll=rng.NextDouble();
                if(roll<.4)
                {
                    var arc=MathF.PI/6+(float)rng.NextDouble()*MathF.PI*5/6;
                    m.FacingAngle+=(rng.NextDouble()<.5?-1:1)*arc;
                    _wander=1+(float)rng.NextDouble()*2;
                }
                else if(roll<.7){Enter(m,AiBehavior.Wander);_wander=.5f+(float)rng.NextDouble()*1.5f;}
                else _wander=2+(float)rng.NextDouble()*2;
                break;
            case AiBehavior.Wander:
                if(_wander<=0)
                {
                    _wander=MonsterAI.WanderInterval+(float)rng.NextDouble()*2;
                    var radius=Math.Max(1,m.OriginRoomRadius);
                    if(m.IsCorridorSpawn)
                    {
                        var path=nav.CorridorWander(m,rng);
                        if(path is not null){_path=path;_next=1;}
                    }
                    else
                    {
                        var goal=nav.Offset(nav.Origin(m),rng.Next(-radius,radius+1),rng.Next(-radius,radius+1));
                        var path=nav.Find(m,goal,false);
                        if(path is not null){_path=path;_next=path.Length>1?1:0;}
                    }
                }
                // Idle-to-wander has an intentional short delay. Do not cancel it
                // before its first destination has actually been selected.
                if(!HasPath&&(_path is not null||_wander>=MonsterAI.WanderInterval))
                {Enter(m,AiBehavior.Idle);_wander=.5f+(float)rng.NextDouble()*1.5f;}
                break;
        }
    }

    private void Retreat(MonsterInstance m,PhysicalMonsterNavigation nav,SpatialCoordinate player)
    {
        var delta=nav.Difference(m.Position,LastKnown??player);delta.Z=0;
        if(delta.LengthSquared()<.01f)return;
        delta=Vector3.Normalize(delta)*MonsterAI.CombatRetreatDistance;
        SetPath(m,nav,nav.Offset(nav.Cell(m.Position),(int)MathF.Round(delta.X),(int)MathF.Round(delta.Y)),false);
    }

    private void SetPath(MonsterInstance m,PhysicalMonsterNavigation nav,VoxelAddress goal,bool alert)
    {
        _path=nav.Find(m,goal,alert);_next=_path is {Length:>1}?1:0;
    }

    internal void Move(MonsterInstance m,PhysicalMonsterNavigation nav,SpatialCoordinate player,float radius,float seconds)
        =>Move(m,nav,player,new PhysicalClearanceShape(radius),seconds);

    internal void Move(MonsterInstance m,PhysicalMonsterNavigation nav,SpatialCoordinate player,PhysicalClearanceShape playerShape,float seconds)
    {
        if(m.IsDead||!m.IsActive||m.State!=MonsterState.Alive||m.Tier==SimulationTier.Dormant||m.Behavior==AiBehavior.Dead)return;
        m.AttackCooldownRemaining=Math.Max(0,m.AttackCooldownRemaining-seconds);
        if(m.HealthRegenPerSecond>0&&m.Health<m.MaxHealth)
            m.Health=Math.Min(m.MaxHealth,m.Health+m.HealthRegenPerSecond*seconds);
        if(m.Behavior!=AiBehavior.Attack)
            m.StaminaCurrent=Math.Min(m.StaminaMax,m.StaminaCurrent+m.StaminaRegenPerSecond*seconds);
        if(m.Behavior==AiBehavior.Attack)
        {
            var delta=nav.Difference(player,m.Position);
            m.FacingAngle=MonsterAI.LerpAngle(m.FacingAngle,MathF.Atan2(delta.X,-delta.Y),
                MonsterAI.TurnSpeedRadiansPerSec*2*seconds);
            m.FootstepAccum=0;return;
        }
        if(HasPath)
        {
            var before=m.Position;
            if(nav.TryMove(m,_path![_next],player,playerShape,seconds)){_next++;_blockedTime=0;}
            else if(nav.Difference(before,m.Position).LengthSquared()<.000001f)
            {
                _blockedTime+=seconds;
                if(_blockedTime>1.5f){_path=null;_next=0;_repath=0;_wander=0;_blockedTime=0;}
            }
            else _blockedTime=0;
        }
        else
        {
            m.FootstepAccum=0;
            if((m.Behavior is AiBehavior.Chase or AiBehavior.Search)&&LastKnown is { } last&&nav.TryAttackDoor(m,last))return;
            if(m.Behavior==AiBehavior.Chase&&LastKnown is { } target)
                nav.TryDirectChase(m,target,player,playerShape,seconds);
        }
    }
}
