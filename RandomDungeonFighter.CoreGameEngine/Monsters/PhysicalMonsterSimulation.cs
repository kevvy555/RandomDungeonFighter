using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Monsters;

/// <summary>Runs the 10Hz decision / frame movement cadence against authoritative body actors.</summary>
public sealed class PhysicalMonsterSimulation
{
    private readonly Dictionary<EntityId,PhysicalMonsterBrain> _brains=new();
    private CelestialBodyState? _body;
    private float _accumulator;
    private Random _rng=new(0);

    public IReadOnlyList<MonsterInstance> Advance(GameSessionController controller,Character player,float seconds)
    {
        var body=controller.CurrentDigState;
        var view=controller.GetPhysicalPlayerView();
        if(!ReferenceEquals(_body,body))
        {
            _body=body;_brains.Clear();_accumulator=0;_rng=new Random(controller.Session.Config.Seed);
        }
        if(body is null||player.IsDead||view.Context!=PhysicalMovementContext.Underground)return [];
        var size=controller.Session.Config.SegmentSizeTiles;
        var level=PhysicalDungeonLevel.Resolve(body,VoxelAddress.FromPosition(view.Position,size),size);
        var playerCell=VoxelAddress.FromPosition(view.Position,size);
        var world=new WorldVolumeQueries(size,controller.Session.CreateVolume);
        var nav=new PhysicalMonsterNavigation(world,body);
        var active=body.Monsters.Where(m=>m.UsesPhysicalPosition&&m.IsActive&&!m.IsDead&&m.State==MonsterState.Alive).ToArray();
        var ids=active.Select(m=>m.Id).ToHashSet();
        foreach(var id in _brains.Keys.Where(id=>!ids.Contains(id)).ToArray())_brains.Remove(id);
        _accumulator+=seconds;
        var decide=_accumulator>=MonsterService.AiUpdateInterval;
        var decisionSeconds=_accumulator;
        if(decide)_accumulator=0;
        var attackers=new List<MonsterInstance>();
        var radius=player.CollisionRadius>0?Math.Min(.49f,player.CollisionRadius):.35f;
        foreach(var m in active)
        {
            if(level is { } known?(m.DungeonIndex!=known.DungeonIndex||m.DepthLevel!=known.Index):
                VoxelAddress.FromPosition(m.Position,size).Center.Segment.SegZ!=playerCell.Center.Segment.SegZ||
                Math.Abs(PhysicalSight.Difference(m.Position,view.Position,size).Z)>1)
            { m.Tier=SimulationTier.Dormant;continue; }
            var distance=nav.Difference(m.Position,view.Position).LengthSquared();
            m.Tier=m.EverActivated||distance<=MonsterService.FullTierRange*MonsterService.FullTierRange
                ?SimulationTier.Full:distance<=MonsterService.ReducedTierRange*MonsterService.ReducedTierRange
                    ?SimulationTier.Reduced:SimulationTier.Dormant;
            if(m.Tier==SimulationTier.Dormant)continue;
            if(!_brains.TryGetValue(m.Id,out var brain))_brains[m.Id]=brain=new();
            if(decide)brain.Decide(m,nav,view.Position,decisionSeconds,_rng);
            brain.Move(m,nav,view.Position,radius,seconds);
            if(m.Behavior==AiBehavior.Attack&&m.AttackCooldownRemaining<=0&&m.SwingTimer<=0&&
                m.StaminaCurrent>=MonsterAI.AttackStaminaCost&&
                nav.Difference(m.Position,view.Position).LengthSquared()<=m.AttackRange*m.AttackRange&&
                nav.Visible(m.Position,view.Position))
                attackers.Add(m);
        }
        return attackers;
    }
}
