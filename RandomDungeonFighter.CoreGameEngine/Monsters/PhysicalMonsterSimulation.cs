using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Sound;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Monsters;

/// <summary>Runs the 10Hz decision / frame movement cadence against authoritative body actors.</summary>
public sealed class PhysicalMonsterSimulation
{
    private readonly Dictionary<EntityId,PhysicalMonsterBrain> _brains=new();
    private CelestialBodyState? _body;
    private readonly Dictionary<EntityId,PhysicalFootstepCadence> _steps=new();
    private readonly List<PhysicalSoundCue> _soundCues=new();
    public IReadOnlyList<PhysicalSoundCue> DrainSoundCues()
    {if(_soundCues.Count==0)return Array.Empty<PhysicalSoundCue>();var result=_soundCues.ToArray();_soundCues.Clear();return result;}
    private float _accumulator;
    private PhysicalRandom _rng=new(0);

    public PhysicalAiSave? Capture(GameSession session)
    {
        if(_body is null)return null;
        var id=session.SphereDigStates.FirstOrDefault(p=>ReferenceEquals(p.Value,_body)).Key;
        if(id==Guid.Empty)return null;
        var live=_body.Monsters.Where(m=>m.IsActive&&!m.IsDead).Select(m=>m.Id).ToHashSet();
        return new PhysicalAiSave{BodyId=id,RandomState=_rng.State,Accumulator=_accumulator,
            Brains=_brains.Where(p=>live.Contains(p.Key)).Select(p=>p.Value.Capture(p.Key.Value)).ToList()};
    }

    public void Restore(PhysicalAiSave state,GameSession session)
    {
        _body=session.SphereDigStates[state.BodyId];
        _rng=new(state.RandomState);_accumulator=state.Accumulator;
        _brains.Clear();_steps.Clear();_soundCues.Clear();
        foreach(var brain in state.Brains)_brains.Add(new EntityId(brain.ActorId),PhysicalMonsterBrain.Restore(brain));
    }

    public IReadOnlyList<MonsterInstance> Advance(GameSessionController controller,Character player,float seconds)
    {
        var body=controller.CurrentDigState;
        var view=controller.GetPhysicalPlayerView();
        if(!ReferenceEquals(_body,body))
        {
            _body=body;_brains.Clear();_steps.Clear();_soundCues.Clear();_accumulator=0;_rng=new PhysicalRandom(unchecked((ulong)controller.Session.Config.Seed));
        }
        if(!float.IsFinite(seconds)||seconds<0)throw new ArgumentOutOfRangeException(nameof(seconds));
        if(body is null||player.IsDead||view.Context!=PhysicalMovementContext.Underground)
        {
            if(body is not null)foreach(var monster in body.Monsters)monster.Tier=SimulationTier.Dormant;
            return [];
        }
        var size=controller.Session.Config.SegmentSizeTiles;
        var level=PhysicalDungeonLevel.Resolve(body,VoxelAddress.FromPosition(view.Position,size),size);
        var world=new WorldVolumeQueries(size,controller.Session.CreateVolume);
        var nav=new PhysicalMonsterNavigation(world,body,controller.Session.Spatial is { } spatial?spatial.NotifyEntitySegmentChanged:null,_soundCues.Add,controller.GetInjuryModifiers);
        var active=body.Monsters.Where(m=>m.UsesPhysicalPosition&&m.IsActive&&!m.IsDead&&m.State==MonsterState.Alive).ToArray();
        var ids=active.Select(m=>m.Id).ToHashSet();
        foreach(var id in _brains.Keys.Where(id=>!ids.Contains(id)).ToArray())_brains.Remove(id);
        foreach(var id in _steps.Keys.Where(id=>!ids.Contains(id)).ToArray())_steps.Remove(id);
        _accumulator+=seconds;
        var decide=_accumulator>=MonsterService.AiUpdateInterval;
        var decisionSeconds=_accumulator;
        if(decide)_accumulator=0;
        var attackers=new List<MonsterInstance>();
        var radius=controller.PhysicalCollisionRadius;
        foreach(var m in active)
        {
            if(level is { } known?(m.DungeonIndex!=known.DungeonIndex||m.DepthLevel!=known.Index):
                Math.Abs(PhysicalSight.Difference(m.Position,view.Position,size).Z)>1)
            { m.Tier=SimulationTier.Dormant;continue; }
            var distance=nav.Difference(m.Position,view.Position).LengthSquared();
            m.Tier=m.EverActivated||distance<=MonsterService.FullTierRange*MonsterService.FullTierRange
                ?SimulationTier.Full:distance<=MonsterService.ReducedTierRange*MonsterService.ReducedTierRange
                    ?SimulationTier.Reduced:SimulationTier.Dormant;
            if(m.Tier==SimulationTier.Dormant)continue;
            nav.RecoverOverlap(m,view.Position,radius,controller.GetPlayerEffectiveStrength());
            if(!_brains.TryGetValue(m.Id,out var brain))_brains[m.Id]=brain=new();
            var before=m.Position;
            brain.Move(m,nav,view.Position,radius,seconds);
            if(!_steps.TryGetValue(m.Id,out var steps))_steps[m.Id]=steps=new();
            if(steps.Advance(nav.Difference(m.Position,before).Length(),true))
                _soundCues.Add(new(GameSoundId.MonsterFootstep,m.Position));
            if(m.Behavior==AiBehavior.Attack&&m.AttackCooldownRemaining<=0&&m.SwingTimer<=0&&
                m.StaminaCurrent>=MonsterAI.AttackStaminaCost&&
                nav.Difference(m.Position,view.Position).LengthSquared()<=m.AttackRange*m.AttackRange&&
                nav.Visible(m.Position,view.Position)&&!nav.AllyBlocks(m,view.Position))
                attackers.Add(m);
        }
        // Match legacy phase order: movement/attack intent precedes throttled decisions.
        if(decide)
            foreach(var m in active)
                if(m.Tier!=SimulationTier.Dormant&&_brains.TryGetValue(m.Id,out var brain))
                    brain.Decide(m,nav,view.Position,decisionSeconds,_rng);
        return attackers;
    }
}
