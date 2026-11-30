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
        var delta=nav.Difference(player,m.Position);
        var distance=delta.LengthSquared();
        var angle=MathF.Atan2(delta.X,-delta.Y);
        var hit=m.WasRecentlyHit;
        if(hit){m.WasRecentlyHit=false;m.FacingAngle=angle;}
        var awareness=(float)Math.Clamp(nav.Injury(m).AwarenessMultiplier,0,1);
        var see=distance<=m.VisionRange*m.VisionRange*awareness*awareness &&
            Math.Abs(MonsterAI.NormalizeAngle(angle-m.FacingAngle))<=m.VisionArcDegrees*MathF.PI/360 &&
            nav.Visible(m.Position,player);
        if(see||hit)LastKnown=player;
        var low=m.StaminaCurrent<m.StaminaMax*MonsterAI.StaminaLowRatio;
        var recovered=m.StaminaCurrent>=m.StaminaMax*MonsterAI.StaminaRecoveryRatio;
        if(m.Behavior==AiBehavior.CombatRecovery)
        {
            if(hit||recovered)Enter(m,see?AiBehavior.Chase:AiBehavior.Search);
            else { if(!HasPath)Retreat(m,nav,player);return; }
        }
        if((m.Behavior is AiBehavior.Chase or AiBehavior.Attack)&&low)
        {
            Enter(m,AiBehavior.CombatRecovery);Retreat(m,nav,player);return;
        }
        if(see)
        {
            m.EverActivated=true;
            if(distance<=m.AttackRange*m.AttackRange){Enter(m,AiBehavior.Attack);return;}
            if(m.Behavior!=AiBehavior.Chase)Enter(m,AiBehavior.Chase);
            m.StateTimer=MonsterAI.ChaseTimeout;
        }
        else if(hit)Enter(m,AiBehavior.Search);
        else if(m.Behavior==AiBehavior.Attack)Enter(m,AiBehavior.Chase);
        else if(m.Behavior==AiBehavior.Chase)
        {
            m.StateTimer-=dt;
            if(m.StateTimer<=0)Enter(m,AiBehavior.Search);
        }
        else if(m.Behavior is AiBehavior.Search or AiBehavior.Investigate)
        {
            m.StateTimer-=dt;
            if(m.StateTimer<=0)Enter(m,m.IsCorridorSpawn?AiBehavior.Wander:AiBehavior.Return);
        }
        ChoosePath(m,nav,dt,rng);
    }

    private bool HasPath=>_path is not null&&_next<_path.Length;
    private void Enter(MonsterInstance m,AiBehavior behavior)
    {
        if(m.Behavior==behavior)return;
        m.Behavior=behavior;_path=null;_next=0;_repath=0;
        if(behavior==AiBehavior.Chase)m.StateTimer=MonsterAI.ChaseTimeout;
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
            case AiBehavior.Investigate:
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
                    m.FacingAngle+= (rng.NextDouble()<.5?-1:1)*(MathF.PI/6+(float)rng.NextDouble()*MathF.PI*5/6);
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
                    var origin=m.IsCorridorSpawn?nav.Cell(m.Position):nav.Origin(m);
                    var goal=m.IsCorridorSpawn
                        ?nav.Offset(origin,rng.Next(-1,2),rng.Next(-1,2))
                        :nav.Offset(origin,rng.Next(-radius,radius+1),rng.Next(-radius,radius+1));
                    SetPath(m,nav,goal,false);
                }
                if(!HasPath){Enter(m,AiBehavior.Idle);_wander=.5f+(float)rng.NextDouble()*1.5f;}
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
    {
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
            if(nav.TryMove(m,_path![_next],player,radius,seconds)){_next++;_blockedTime=0;}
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
            if((m.Behavior is AiBehavior.Chase or AiBehavior.Search) && LastKnown is { } last)
                nav.TryAttackDoor(m,last);
        }
    }
}
