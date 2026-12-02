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
    private readonly Dictionary<Guid,PhysicalAiSave> _inactive=new();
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

    public IReadOnlyList<PhysicalAiSave> CaptureInactive(GameSession session)=>_inactive.Values
        .Where(s=>session.SphereDigStates.ContainsKey(s.BodyId)).OrderBy(s=>s.BodyId)
        .Select(s=>new PhysicalAiSave{BodyId=s.BodyId,RandomState=s.RandomState,Accumulator=s.Accumulator,
            Brains=s.Brains.Where(b=>session.SphereDigStates[s.BodyId].Monsters.Any(m=>m.Id.Value==b.ActorId&&m.IsActive&&!m.IsDead)).ToList()}).ToArray();

    public void RestoreInactive(IEnumerable<PhysicalAiSave> states)
    {
        _inactive.Clear();
        foreach(var state in states)_inactive.Add(state.BodyId,state);
    }

    public void Restore(PhysicalAiSave state,GameSession session)
    {
        _body=session.SphereDigStates[state.BodyId];
        _inactive.Remove(state.BodyId);
        _rng=new(state.RandomState);_accumulator=state.Accumulator;
        _brains.Clear();_steps.Clear();_soundCues.Clear();
        foreach(var brain in state.Brains)_brains.Add(new EntityId(brain.ActorId),PhysicalMonsterBrain.Restore(brain));
    }

    internal static SimulationTier ResolveTier(MonsterInstance monster,SpatialCoordinate player,int size,
        int? dungeonIndex,int? levelIndex)
    {
        if(!monster.UsesPhysicalPosition||!monster.IsActive||monster.IsDead||monster.State!=MonsterState.Alive||
            dungeonIndex is { } dungeon&&monster.DungeonIndex!=dungeon||
            levelIndex is { } level&&monster.DepthLevel!=level)return SimulationTier.Dormant;
        var cell=VoxelAddress.FromPosition(monster.Position,size);var target=VoxelAddress.FromPosition(player,size);
        if(cell.Segment.SegZ!=target.Segment.SegZ||cell.Z!=target.Z)return SimulationTier.Dormant;
        var distance=PhysicalSight.Difference(monster.Position,player,size).LengthSquared();
        return monster.EverActivated||distance<=MonsterService.FullTierRange*MonsterService.FullTierRange
            ?SimulationTier.Full:distance<=MonsterService.ReducedTierRange*MonsterService.ReducedTierRange
                ?SimulationTier.Reduced:SimulationTier.Dormant;
    }

    internal void SelectBody(GameSession session,CelestialBodyState? body)
    {
        if(ReferenceEquals(_body,body))return;
        if(Capture(session) is { } previous)
        {
            _inactive[previous.BodyId]=previous;
            foreach(var monster in _body!.Monsters)monster.Tier=SimulationTier.Dormant;
        }
        var id=session.SphereDigStates.FirstOrDefault(p=>ReferenceEquals(p.Value,body)).Key;
        if(id!=Guid.Empty&&_inactive.TryGetValue(id,out var saved))
        {
            Restore(saved,session);return;
        }
        _body=body;_brains.Clear();_steps.Clear();_soundCues.Clear();_accumulator=0;
        _rng=new PhysicalRandom(unchecked((ulong)session.Config.Seed));
    }

    public IReadOnlyList<MonsterInstance> Advance(GameSessionController controller,Character player,float seconds)
    {
        var body=controller.CurrentDigState;
        var view=controller.GetPhysicalPlayerView();
        SelectBody(controller.Session,body);
        if(!float.IsFinite(seconds)||seconds<0)throw new ArgumentOutOfRangeException(nameof(seconds));
        if(body is null||player.IsDead||view.Context!=PhysicalMovementContext.Underground)
        {
            if(body is not null)foreach(var monster in body.Monsters)monster.Tier=SimulationTier.Dormant;
            return [];
        }
        var size=controller.Session.Config.SegmentSizeTiles;
        var playerCell=VoxelAddress.FromPosition(view.Position,size);
        var level=PhysicalDungeonLevel.Resolve(body,playerCell,size);
        // Mining can create unannotated walkable cells. Infer membership only when
        // one generated level occupies that exact elevation, never by nearest Z.
        if(level is null&&body.DungeonLayout is { } layout)
        {
            var matches=layout.Levels.Where(l=>l.AbsZ==playerCell.ToAbsolute(size).Z).Take(2).ToArray();
            if(matches.Length==1)level=matches[0];
            else if(matches.Length>1)
            {
                foreach(var m in body.Monsters)m.Tier=SimulationTier.Dormant;
                return [];
            }
        }
        var world=new WorldVolumeQueries(size,controller.Session.CreateVolume);
        var nav=new PhysicalMonsterNavigation(world,body,controller.Session.Spatial is { } spatial?spatial.NotifyEntitySegmentChanged:null,_soundCues.Add,controller.GetInjuryModifiers,controller.ResolveMonsterClearance,controller.AnatomyCalibration);
        var active=body.Monsters.Where(m=>m.UsesPhysicalPosition&&m.IsActive&&!m.IsDead&&m.State==MonsterState.Alive).ToArray();
        var ids=active.Select(m=>m.Id).ToHashSet();
        foreach(var id in _brains.Keys.Where(id=>!ids.Contains(id)).ToArray())_brains.Remove(id);
        foreach(var id in _steps.Keys.Where(id=>!ids.Contains(id)).ToArray())_steps.Remove(id);
        _accumulator+=seconds;
        var decide=_accumulator>=MonsterService.AiUpdateInterval;
        var decisionSeconds=_accumulator;
        if(decide)_accumulator=0;
        var attackers=new List<MonsterInstance>();
        var playerShape=controller.PhysicalClearance;
        foreach(var m in active)
        {
            m.Tier=ResolveTier(m,view.Position,size,level?.DungeonIndex,level?.Index);
            if(m.Tier==SimulationTier.Dormant)continue;
            nav.RecoverOverlap(m,view.Position,playerShape,controller.GetPlayerEffectiveStrength());
            if(!_brains.TryGetValue(m.Id,out var brain))_brains[m.Id]=brain=new();
            var before=m.Position;
            brain.Move(m,nav,view.Position,playerShape,seconds);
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
