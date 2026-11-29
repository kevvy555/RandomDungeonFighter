using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Combat.Motion;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

namespace RandomDungeonFighter.CoreGameEngine.Arena;

/// <summary>Termination state for a combat simulation run.</summary>
public enum CombatSimulationState
{
    NotStarted,
    Running,
    Completed,
    Cancelled
}

/// <summary>
/// Round-based 1v1 melee orchestrator for the combat test tool.
/// </summary>
public sealed class CombatSimulationRunner
{
    private static readonly AttackMotionPhase DefaultPhase = AttackMotionScripts.Forward.Phases[0];

    private readonly CombatSimulationBootstrap _bootstrap;
    private readonly CombatArenaSessionFactory _sessionFactory;
    private readonly CombatTestActionRecorder _recorder;

    private CombatScenario? _scenario;
    private CombatArenaSession? _session;
    private CancellationTokenSource? _cancellation;
    private int _currentRound;
    private int _totalActions;
    private double _simulationTimeSeconds;
    private string _terminationReason = string.Empty;
    private CombatSimulationState _state = CombatSimulationState.NotStarted;
    private List<CombatantSnapshot>? _initialSnapshots;

    public CombatSimulationRunner(CombatSimulationBootstrap bootstrap)
    {
        _bootstrap = bootstrap ?? throw new ArgumentNullException(nameof(bootstrap));
        _sessionFactory = new CombatArenaSessionFactory(bootstrap);
        _recorder = new CombatTestActionRecorder(bootstrap.ItemStorage);
    }

    public CombatSimulationState State => _state;
    public int CurrentRound => _currentRound;
    public int TotalActions => _totalActions;
    public double SimulationTimeSeconds => _simulationTimeSeconds;
    public string TerminationReason => _terminationReason;
    public IReadOnlyList<CombatTestRoundRecord> Rounds => _recorder.Rounds;
    public Character? Player => _session?.Player;
    public MonsterInstance? Monster => _session?.Monster;

    public event Action? SimulationUpdated;

    public void Initialize(CombatScenario scenario)
    {
        ArgumentNullException.ThrowIfNull(scenario);
        _scenario = scenario;
        _session = _sessionFactory.Create(scenario);
        _recorder.Reset();
        _currentRound = 0;
        _totalActions = 0;
        _simulationTimeSeconds = 0;
        _terminationReason = string.Empty;
        _state = CombatSimulationState.Running;
        _cancellation = new CancellationTokenSource();

        _initialSnapshots = new List<CombatantSnapshot>
        {
            CombatantSnapshotBuilder.FromPlayer(_session.Player, _bootstrap.ItemStorage),
            CombatantSnapshotBuilder.FromMonster(_session.Monster, _bootstrap.ItemStorage)
        };

        SimulationUpdated?.Invoke();
    }

    public bool StepRound()
    {
        EnsureRunning();
        if (IsTerminated())
            return false;

        _currentRound++;
        _recorder.BeginRound(_currentRound, _simulationTimeSeconds);

        var actionOrder = 0;
        if (ShouldExecutePlayerAction())
        {
            actionOrder++;
            ExecutePlayerAction(_currentRound, actionOrder);
            if (IsTerminated())
            {
                _recorder.EndRound(_simulationTimeSeconds, continued: false);
                return false;
            }
        }

        if (ShouldExecuteMonsterAction())
        {
            actionOrder++;
            ExecuteMonsterAction(_currentRound, actionOrder);
        }
        else if (_scenario!.AttackMode == CombatAttackMode.Both)
        {
            var skipReason = GetMonsterSkipReason();
            if (skipReason is not null)
            {
                actionOrder++;
                RecordSkippedAction(_currentRound, actionOrder, CombatantSide.Monster, CombatantSide.Player, skipReason);
            }
        }

        var continued = !IsTerminated();
        _recorder.EndRound(_simulationTimeSeconds, continued);
        SimulationUpdated?.Invoke();
        return continued;
    }

    public void RunToCompletion()
    {
        EnsureRunning();
        while (StepRound() && !IsCancellationRequested())
        {
        }

        if (IsCancellationRequested())
            Complete("Cancelled");
        else if (_state == CombatSimulationState.Running)
            Complete(_terminationReason.Length > 0 ? _terminationReason : "MaxRoundsReached");
    }

    public void Cancel()
    {
        _cancellation?.Cancel();
        if (_state == CombatSimulationState.Running)
            Complete("Cancelled");
    }

    public CombatTestReport BuildReport()
    {
        if (_scenario is null || _session is null || _initialSnapshots is null)
            throw new InvalidOperationException("Simulation has not been initialized.");

        var finalSnapshots = new List<CombatantSnapshot>
        {
            CombatantSnapshotBuilder.FromPlayer(_session.Player, _bootstrap.ItemStorage),
            CombatantSnapshotBuilder.FromMonster(_session.Monster, _bootstrap.ItemStorage)
        };

        var reason = _terminationReason.Length > 0 ? _terminationReason : "Unknown";
        var summary = CombatTestSummaryBuilder.Build(
            _scenario,
            _recorder.Rounds,
            finalSnapshots,
            reason,
            _simulationTimeSeconds);

        return new CombatTestReport
        {
            Scenario = _scenario,
            InitialCombatants = _initialSnapshots,
            FinalCombatants = finalSnapshots,
            Rounds = _recorder.Rounds.ToList(),
            Summary = summary,
            GeneratedAtUtc = DateTime.UtcNow
        };
    }

    private void ExecutePlayerAction(int round, int actionOrder)
    {
        var player = _session!.Player;
        var monster = _session.Monster;
        var startTime = _simulationTimeSeconds;

        if (!CanActorAttack(player, out var skipReason))
        {
            RecordSkippedAction(round, actionOrder, CombatantSide.Player, CombatantSide.Monster, skipReason!);
            EvaluateTerminationAfterAction();
            return;
        }

        var request = BuildPlayerRequest(player);
        var result = _bootstrap.MeleeCombatService.ResolvePlayerVsNearestMonster(request);
        var endTime = AdvanceTimeAfterAction(player, startTime);

        _recorder.RecordAction(
            round, actionOrder, CombatantSide.Player, CombatantSide.Monster,
            startTime, endTime, result.Kind, player, monster, result.HitOutcome);

        _totalActions++;
        EvaluateTerminationAfterAction();
    }

    private void ExecuteMonsterAction(int round, int actionOrder)
    {
        var player = _session!.Player;
        var monster = _session.Monster;
        var startTime = _simulationTimeSeconds;

        if (!CanActorAttack(monster, out var skipReason))
        {
            RecordSkippedAction(round, actionOrder, CombatantSide.Monster, CombatantSide.Player, skipReason!);
            EvaluateTerminationAfterAction();
            return;
        }

        var request = BuildMonsterRequest(monster, player);
        var result = _bootstrap.MeleeCombatService.ResolveMonsterVsPlayer(request);
        var endTime = AdvanceTimeAfterAction(monster, startTime);

        _recorder.RecordAction(
            round, actionOrder, CombatantSide.Monster, CombatantSide.Player,
            startTime, endTime, result.Kind, player, monster, result.HitOutcome);

        _totalActions++;
        EvaluateTerminationAfterAction();
    }

    private void RecordSkippedAction(int round, int actionOrder, CombatantSide actor, CombatantSide defender, string skipReason)
    {
        var startTime = _simulationTimeSeconds;
        var endTime = startTime + GetInterActionDelay();
        _simulationTimeSeconds = endTime;

        _recorder.RecordAction(
            round, actionOrder, actor, defender,
            startTime, endTime, MeleeStrikeOutcomeKind.NoTargetInRange,
            _session!.Player, _session.Monster, skipReason: skipReason);

        _totalActions++;
    }

    private double AdvanceTimeAfterAction(CreatureEntity actor, double startTime)
    {
        var duration = GetActionDuration(actor);
        var delta = duration + GetInterActionDelay();
        TickSimulation(delta);
        return _simulationTimeSeconds;
    }

    private void TickSimulation(double deltaSeconds)
    {
        if (deltaSeconds <= 0)
            return;

        var player = _session!.Player;
        var monster = _session.Monster;

        _bootstrap.BleedService.Update(player, deltaSeconds);
        _bootstrap.BleedService.Update(monster, deltaSeconds);
        _bootstrap.DeathTimerService.Tick(player, deltaSeconds);
        _bootstrap.DeathTimerService.Tick(monster, deltaSeconds);

        _simulationTimeSeconds += deltaSeconds;
    }

    private double GetActionDuration(CreatureEntity actor)
    {
        var settings = _scenario!.ResolvedTimeSettings;
        if (!settings.UseAttackDuration)
            return settings.MinimumAttackDurationSeconds;

        var attackSpeed = 1.0;
        if (actor.MainHandItemId is { } weaponId)
        {
            var weapon = _bootstrap.ItemStorage.GetItem(weaponId);
            if (weapon is not null)
            {
                var stats = _bootstrap.DerivedStatsService.ComputeItem(
                    weapon, actor, _bootstrap.DefinitionStore);
                attackSpeed = Math.Max(0.1, stats.AttackSpeedFactor);
            }
        }

        var baseDuration = SwingMotionDuration.ComputeTotalSeconds(AttackId.Forward);
        return Math.Max(settings.MinimumAttackDurationSeconds, baseDuration / attackSpeed);
    }

    private double GetInterActionDelay() => _scenario!.ResolvedTimeSettings.InterActionDelaySeconds;

    private bool ShouldExecutePlayerAction() =>
        _scenario!.AttackMode is CombatAttackMode.PlayerOnly or CombatAttackMode.Both;

    private bool ShouldExecuteMonsterAction()
    {
        if (_scenario!.AttackMode is CombatAttackMode.MonsterOnly or CombatAttackMode.Both)
            return CanActorAttack(_session!.Monster, out _);
        return false;
    }

    private string? GetMonsterSkipReason()
    {
        if (CanActorAttack(_session!.Monster, out _))
            return null;
        return GetActorSkipReason(_session.Monster);
    }

    private bool CanActorAttack(CreatureEntity actor, out string? skipReason)
    {
        skipReason = GetActorSkipReason(actor);
        return skipReason is null;
    }

    private string? GetActorSkipReason(CreatureEntity actor)
    {
        if (actor.IsDead || actor.Blood.IsLethalLoss)
            return "Actor is dead";
        if (actor.MainHandItemId is null)
            return "No attack source";

        var weapon = _bootstrap.ItemStorage.GetItem(actor.MainHandItemId.Value);
        if (!WeaponMeleeUsability.IsWeaponUsableForMelee(weapon))
            return "Weapon broken or unusable";

        return null;
    }

    private void EvaluateTerminationAfterAction()
    {
        if (_state != CombatSimulationState.Running)
            return;

        var playerDead = _session!.Player.IsDead || _session.Player.Blood.IsLethalLoss;
        var monsterDead = _session.Monster.IsDead || _session.Monster.Blood.IsLethalLoss;

        if (playerDead && monsterDead)
        {
            Complete("BothCombatantsDead");
            return;
        }

        switch (_scenario!.StopCondition)
        {
            case CombatStopCondition.FirstDeath when playerDead || monsterDead:
                Complete(playerDead ? "PlayerDied" : "MonsterDied");
                return;
            case CombatStopCondition.BothDead when playerDead && monsterDead:
                Complete("BothCombatantsDead");
                return;
        }

        if (playerDead)
        {
            Complete("PlayerDied");
            return;
        }

        if (monsterDead)
        {
            Complete("MonsterDied");
            return;
        }

        if (_currentRound >= _scenario.MaxRounds)
            Complete("MaxRoundsReached");
    }

    private bool IsTerminated() => _state is CombatSimulationState.Completed or CombatSimulationState.Cancelled;

    private void Complete(string reason)
    {
        _terminationReason = reason;
        _state = CombatSimulationState.Completed;
        SimulationUpdated?.Invoke();
    }

    private void EnsureRunning()
    {
        if (_scenario is null || _session is null)
            throw new InvalidOperationException("Call Initialize before running the simulation.");
        if (_state == CombatSimulationState.Completed)
            throw new InvalidOperationException("Simulation already completed.");
    }

    private bool IsCancellationRequested() => _cancellation?.IsCancellationRequested == true;

    private PlayerMeleeAttackRequest BuildPlayerRequest(Character player)
    {
        return new PlayerMeleeAttackRequest
        {
            Attacker = player,
            AttackerFacingRadians = player.FacingAngle,
            PlayerAbsX = player.X,
            PlayerAbsY = player.Y,
            PlayerAbsZ = (long)player.Z,
            DepthLevel = CombatArenaLayout.DepthLevel,
            PlayerDungeonIndex = CombatArenaLayout.DungeonIndex,
            WeaponReachTiles = CombatArenaLayout.DefaultWeaponReachTiles,
            SwingShape = DefaultPhase.Shape,
            ShapeGeometry = DefaultPhase.Geometry,
            HeightAim = DefaultPhase.HeightAim,
            Posture = PostureModifier.Neutral,
            DropLocation = PlacedLocationContext.Dungeon
        };
    }

    private MonsterMeleeAttackRequest BuildMonsterRequest(MonsterInstance monster, Character player)
    {
        return new MonsterMeleeAttackRequest
        {
            Attacker = monster,
            AttackerFacingRadians = monster.FacingAngle,
            Player = player,
            DefenderFacingRadians = player.FacingAngle,
            PlayerAbsX = player.X,
            PlayerAbsY = player.Y,
            PlayerAbsZ = (long)player.Z,
            DepthLevel = CombatArenaLayout.DepthLevel,
            PlayerDungeonIndex = CombatArenaLayout.DungeonIndex,
            WeaponReachTiles = CombatArenaLayout.DefaultWeaponReachTiles,
            SwingShape = DefaultPhase.Shape,
            ShapeGeometry = DefaultPhase.Geometry,
            HeightAim = DefaultPhase.HeightAim,
            Posture = PostureModifier.Neutral,
            DropLocation = PlacedLocationContext.Dungeon
        };
    }
}
