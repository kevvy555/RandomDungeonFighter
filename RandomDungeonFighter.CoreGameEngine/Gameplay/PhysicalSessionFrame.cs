using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Sound;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Items.Processing;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Monsters;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Services;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

/// <summary>Core frame owner for the continuous physical session. The host submits intent
/// once; presentation never advances the clock or maintenance independently.</summary>
public sealed class PhysicalSessionFrame(GameTimeService clock, GameSettings settings,
    CharacterService characters, IDerivedStatsService derived, IDefinitionStore? definitions, PhysicalDungeonPopulation? population = null, PhysicalCombatSession? combat = null, WorldObjects.DeferredContentGeneratorRegistry? deferred = null)
{
    private readonly DeathTimerService _deathTimers = new();
    private readonly CorpseDecayService _decay = new(clock, settings);
    private readonly ScrapCleanupService _scrap = new(clock, settings);
    private DungeonFrameMaintenance _maintenance = new();
    private GameSession? _session;
    private readonly PhysicalMonsterLifecycle? _lifecycle=definitions is not null ? new(definitions,characters.ItemStorage) : null;
    private PhysicalRandom _rewards = new(0);
    private PhysicalMonsterSimulation _monsters=new();
    private readonly List<PhysicalSoundCue> _soundCues=new();
    private readonly PhysicalFootstepCadence _playerSteps=new();
    private float _bleedTrailSeconds;
    private readonly List<PhysicalCombatFeedback> _feedback=new();
    public IReadOnlyList<PhysicalCombatFeedback> DrainFeedback()
    {
        if(_feedback.Count==0)return Array.Empty<PhysicalCombatFeedback>();
        var result=_feedback.ToArray();_feedback.Clear();return result;
    }
    public IReadOnlyList<PhysicalSoundCue> DrainSoundCues()
    {
        if(_soundCues.Count==0)return Array.Empty<PhysicalSoundCue>();
        var result=_soundCues.ToArray();_soundCues.Clear();return result;
    }
    private System.Numerics.Vector3? _pendingAttack;
    private int? _pendingKick;
    private bool _pendingNod;
    public void RequestPlayerNod()=>_pendingNod=true;
    public void RequestPlayerKick(int side){if(side is 0 or 1)_pendingKick=side;}
    public void ClearPendingActions(){_pendingAttack=null;_pendingKick=null;_pendingNod=false;}
    public void RequestPlayerAttack(System.Numerics.Vector3 direction)
    { _interactionMessage=null;_pendingAttack=direction; }
    public Animation.PhysicalRigSnapshot? GetPose(Items.Common.EntityId id)=>combat?.GetPose(id);
    public Animation.WalkTuning? WalkTuning=>combat?.WalkTuning;
    private readonly PhysicalWorldInteraction _interaction=new(characters,definitions,deferred);
    private string? _interactionMessage;
    public void Interact(GameSessionController controller,System.Numerics.Vector3 direction)
    {
        if(clock.IsPaused||!controller.IsPlaying)return;
        AttachSession(controller.Session);
        _interactionMessage=_interaction.Interact(controller,direction,_soundCues.Add);
        if(characters.GetCurrentCharacter() is { } player)CharacterCarryState.Refresh(player,characters.GetItem,derived,definitions);
        if(!string.IsNullOrWhiteSpace(_interactionMessage))_feedback.Add(new(_interactionMessage,PhysicalFeedbackKind.Information));
    }
    public (bool Success,string Message) DropInventoryObject(GameSessionController controller,Items.Common.EntityId id)
    {
        // An explicit inventory command is allowed while simulation is paused by the inventory screen.
        if(!controller.IsPlaying)return (false,"Game is not active");
        AttachSession(controller.Session);
        var result=_interaction.DropInventoryObject(controller,id,clock.TotalGameSeconds);
        if(result.Success&&characters.GetCurrentCharacter() is { } character)
            CharacterCarryState.Refresh(character,characters.GetItem,derived,definitions);
        _interactionMessage=result.Message;
        return result;
    }
    public string LastAction=>_interactionMessage??combat?.LastAction??string.Empty;

    /// <summary>Bind the canonical session before input or capture; reattachment
    /// to the same session retains all accepted actions and AI state.</summary>
    public void AttachSession(GameSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if(ReferenceEquals(_session,session))return;

        if(_session is not null)ClearPendingActions();
        // Publish the attachment only after runtime restoration succeeds. A failed
        // restore must not make a retry look like an already initialized session.
        _session = null;
        _maintenance = new DungeonFrameMaintenance();
        _monsters=new();combat?.Reset(session.Config.Seed);_interactionMessage=null;
        _playerSteps.Reset();_bleedTrailSeconds=0;_soundCues.Clear();_feedback.Clear();
        if(characters.GetCurrentCharacter() is { } current)_lifecycle?.BindCreatureMaterials(current);
        _rewards = new PhysicalRandom(unchecked((ulong)session.Config.Seed));
        if(_lifecycle is not null)
            foreach(var state in session.SphereDigStates.Values)
            {
                _lifecycle.BindRestoredResources(state);
                PhysicalCorpseStacks.Rebuild(state,session.Config.SegmentSizeTiles);
                // Clear orphan timers before restoring accepted actions.
                foreach(var actor in state.Monsters.Concat(state.DeadMonsters))actor.SwingTimer=0;
            }
        if(session.SavedPhysicalRuntime is { } runtime)
        {
            _rewards=new(runtime.RewardRandomState);
            _maintenance.RestoreCleanupDays(session,runtime.ScrapCleanupDays);
            _monsters.RestoreInactive(runtime.InactiveAi);
            if(runtime.Ai is { } ai)_monsters.Restore(ai,session);
            combat?.RestoreRuntime(runtime,session,characters.GetCurrentCharacter());
        }
        _session = session;
    }

    public void CaptureRuntime(GameSession session)
    {
        AttachSession(session);
        var state=combat?.CaptureRuntime()??new PhysicalRuntimeSave();
        state.RewardRandomState=_rewards.State;
        state.Ai=_monsters.Capture(session);
        state.InactiveAi=_monsters.CaptureInactive(session).ToList();
        state.ScrapCleanupDays=_maintenance.CaptureCleanupDays(session);
        session.SavedPhysicalRuntime=state;
    }

    private void DepositBleedingTrails(GameSessionController controller, CelestialBodyState? body,
        Character? player, PhysicalPlayerView view, float seconds)
    {
        if (body is null || view.Context != PhysicalMovementContext.Underground)
        {
            _bleedTrailSeconds = 0;
            return;
        }
        _bleedTrailSeconds += seconds;
        if (_bleedTrailSeconds < .25f) return;
        _bleedTrailSeconds = 0;
        var world = new WorldVolumeQueries(controller.Session.Config.SegmentSizeTiles, controller.Session.CreateVolume);
        void Deposit(CreatureEntity actor, SpatialCoordinate position)
        {
            if (actor.IsDead || !actor.IsActive || actor.TotalBleedRate <= 0) return;
            var intensity = Math.Clamp((int)(actor.TotalBleedRate * 40.0), 2, 10);
            body.BloodMarks.Add(world, position, intensity, actor.Blood.BloodColorPacked);
        }
        if (player is not null) Deposit(player, view.Position);
        foreach (var monster in body.Monsters)
            if (monster.UsesPhysicalPosition) Deposit(monster, monster.Position);
    }

    public void Advance(GameSessionController controller, InputState input, int verticalDirection,
        float seconds, float swingCooldownSeconds = 0)
    {
        ArgumentNullException.ThrowIfNull(controller);
        if(combat is not null&&combat.AnatomyCalibration?.MetresPerTile!=controller.AnatomyCalibration?.MetresPerTile)
            throw new InvalidOperationException("Combat and movement must share the session anatomy calibration.");
        if (!float.IsFinite(seconds) || seconds < 0) throw new ArgumentOutOfRangeException(nameof(seconds));
        if (!float.IsFinite(swingCooldownSeconds) || swingCooldownSeconds < 0)
            throw new ArgumentOutOfRangeException(nameof(swingCooldownSeconds));
        if (verticalDirection is < -1 or > 1) throw new ArgumentOutOfRangeException(nameof(verticalDirection));
        if (characters.GetCurrentCharacter() is { IsDead: true }) controller.IsPlaying = false;
        if (!controller.IsPlaying || clock.IsPaused || seconds == 0)
        {
            ClearPendingActions();
            clock.Update(0);
            return;
        }
        AttachSession(controller.Session);

        var character = characters.GetCurrentCharacter();
        var playerWasAlive=character is {IsDead:false};
        if (character is not null)
            CharacterCarryState.Refresh(character, characters.GetItem, derived, definitions);

        clock.Update(seconds);
        var before=controller.GetPhysicalPlayerView();
        controller.StrideSpeedMultiplier=character is {IsDead:false}
            ?combat?.GetStrideMultiplier(character.Id)??1:1;
        controller.UpdatePhysical(input, verticalDirection, seconds);
        var after=controller.GetPhysicalPlayerView();
        var travel=PhysicalSight.Difference(after.Position,before.Position,controller.Session.Config.SegmentSizeTiles).Length();
        if(_playerSteps.Advance(travel,controller.IsPhysicalGrounded&&before.BodyId==after.BodyId&&
            before.Context==PhysicalMovementContext.Underground&&after.Context==before.Context))
            _soundCues.Add(new(GameSoundId.PlayerFootstep));
        // Legacy scene ran this separate between-swing regeneration after the
        // movement controller's idle regeneration. Retain that ordering/rate.
        _maintenance.RegenerateAfterSwing(character, combat?.PlayerCooldown??swingCooldownSeconds, seconds);

        // Process the active physical body's existing entities, not legacy
        // projection-only actor coordinates. Population/AI and terminal death
        // transitions are still owned by their separate migration stories.
        population?.EnsureCurrentLevel(controller);
        var body = controller.CurrentDigState;
        _lifecycle?.TickBleeding(body,character,seconds);
        DepositBleedingTrails(controller, body, character, after, seconds);
        var attackers=character is not null&&combat is not null?_monsters.Advance(controller,character,seconds):Array.Empty<MonsterInstance>();
        if(_pendingAttack is { } attack)combat?.RequestPlayerAttack(attack);
        if(_pendingKick is { } side)combat?.RequestPlayerKick(side);
        if(_pendingNod)combat?.RequestPlayerNod();
        ClearPendingActions();
        combat?.Advance(controller,character,attackers,seconds,clock.TotalGameSeconds);
        if(combat is not null){_soundCues.AddRange(combat.DrainSoundCues());_feedback.AddRange(combat.DrainFeedback());}
        _soundCues.AddRange(_monsters.DrainSoundCues());
        var living = new List<CreatureEntity>();
        if (character is not null && !character.IsDead) living.Add(character);
        if (body is not null)
            living.AddRange(body.Monsters.Where(m => m.UsesPhysicalPosition && !m.IsDead));
        _maintenance.CompleteFrame(clock, _deathTimers, _decay, _scrap, living,
            body?.DeadMonsters.Where(m => m.UsesPhysicalPosition), body);
        if(playerWasAlive&&character is {IsDead:true})
        {
            PhysicalMonsterLifecycle.StampDeath(character,clock.TotalGameSeconds,after.FacingAngle);
            controller.IsPlaying = false;
        }
        if(body is not null && _lifecycle is not null)
            _lifecycle.CompleteDeaths(body,new WorldVolumeQueries(controller.Session.Config.SegmentSizeTiles,
                controller.Session.CreateVolume),character,clock.TotalGameSeconds,_rewards);
    }
}
