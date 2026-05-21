using Microsoft.Xna.Framework;
using Nez;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Combat.Motion;
using RandomDungeonFighter.CoreGameEngine.Combat.Swing;
using RandomDungeonFighter.CoreGameEngine.Input;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;
using RandomDungeonFighter.CoreGameEngine.Sound;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.GraphicsEngine.Rendering;
using RandomDungeonFighter.GraphicsEngine.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.GraphicsEngine.Services.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Scenes;

/// <summary>
/// Owns all melee combat logic: attack motion, hit resolution, context resolution,
/// monster melee runners, debug hitbox overlay, animation event routing,
/// player swing selection (mining vs combat), and death timer ticking.
/// </summary>
internal sealed class DungeonMeleeCombatController
{
    private readonly CharacterService _characterService;
    private readonly GameSessionController _sessionController;
    private readonly DungeonRenderCoordinator _rendering;
    private readonly DungeonPlayerAttackState _attack;
    private readonly CreatureMeleeCombatService? _creatureMeleeCombat;
    private readonly DungeonCombatPresentationController _combatPresentation;
    private readonly SoundService? _soundService;
    private readonly MonsterService? _monsterService;
    /// <summary>True while a mining swing may have frozen the limb clip at wall impact; cleared when dig swing timer ends.</summary>
    private bool _miningLimbWallStopPending;
    private readonly DungeonMonsterController _monsters;
    private readonly FloatingTextManager _floatingTextMgr;
    private readonly GripAssessmentService _gripAssessmentService;
    private readonly ComponentRenderState _renderState;
    private readonly DungeonHudController _hud;
    private readonly DungeonCombatPipeline? _combatPipeline;
    private readonly Func<SegmentWorld> _getWorld;
    private readonly Func<double, bool> _tryAttackHoveredDoor;
    private readonly IPlayerNaturalMeleeAttackSource _naturalMeleeSource;
    private float _noWeaponMessageCooldown;

    internal const float PlayerMeleeBaseRecoverySeconds = 0.35f;

    internal DungeonMeleeCombatController(
        CharacterService characterService,
        GameSessionController sessionController,
        DungeonRenderCoordinator rendering,
        DungeonPlayerAttackState attack,
        CreatureMeleeCombatService? creatureMeleeCombat,
        DungeonCombatPresentationController combatPresentation,
        SoundService? soundService,
        MonsterService? monsterService,
        DungeonMonsterController monsters,
        FloatingTextManager floatingTextMgr,
        GripAssessmentService gripAssessmentService,
        ComponentRenderState renderState,
        DungeonHudController hud,
        DungeonCombatPipeline? combatPipeline,
        Func<SegmentWorld> getWorld,
        Func<double, bool> tryAttackHoveredDoor,
        IPlayerNaturalMeleeAttackSource? naturalMeleeSource = null)
    {
        _characterService = characterService;
        _sessionController = sessionController;
        _rendering = rendering;
        _attack = attack;
        _creatureMeleeCombat = creatureMeleeCombat;
        _combatPresentation = combatPresentation;
        _soundService = soundService;
        _monsterService = monsterService;
        _monsters = monsters;
        _floatingTextMgr = floatingTextMgr;
        _gripAssessmentService = gripAssessmentService;
        _renderState = renderState;
        _hud = hud;
        _combatPipeline = combatPipeline;
        _getWorld = getWorld;
        _tryAttackHoveredDoor = tryAttackHoveredDoor;
        _naturalMeleeSource = naturalMeleeSource ?? NullPlayerNaturalMeleeAttackSource.Instance;
    }

    // ── Late-initialized (set after content load) ────────────────────────

    internal CreatureLimbRenderer? PlayerLimbRenderer { get; set; }
    internal DungeonTileRenderer? TileRenderer { get; set; }

    // ── Per-frame update methods ─────────────────────────────────────────

    internal void ProcessPlayerAttackMotion(float dt)
    {
        if (_attack.AttackRunner is null || _creatureMeleeCombat is null)
            return;

        var character = _characterService.GetCurrentCharacter();
        if (character is null || !character.IsActive)
        {
            _attack.AttackRunner = null;
            return;
        }

        var tick = _attack.AttackRunner.Tick(dt);
        _attack.MotionSample = tick;

        _sessionController.FacingAngle = tick.FacingRadians;
        ApplyPlayerWorldPositionFromAbsolute(tick.WorldXTiles, tick.WorldYTiles);

        var ctx = GetPlayerCombatContextResolved();

        if (tick.ShouldResolveHits)
        {
            var melee = _creatureMeleeCombat.ResolvePlayerVsNearestMonster(
                BuildPlayerMeleeCombatRequest(character, ctx));
            foreach (var id in melee.NewlyHitDefenderIds)
                _attack.AttackRunner.AlreadyHitDefenderIds.Add(id);
            ApplyPlayerMeleeResolveFeedback(melee, ctx);
            if (melee.AttackerWeaponDroppedAsScrap)
                InvalidatePlayerHeldWeaponPresentation();
        }

        if (tick.Completed)
        {
            _attack.AttackRunner.GetCompletionFacingPosition(out var face, out var wx, out var wy);
            _sessionController.FacingAngle = face;
            ApplyPlayerWorldPositionFromAbsolute(wx, wy);
            _attack.AttackRunner = null;
        }
    }

    internal void UpdateDebugOverlay()
    {
        if (_creatureMeleeCombat is null)
            return;

        var collisionDbg = _renderState.Collision != ComponentRenderMode.Invisible;
        if (!collisionDbg)
        {
            _creatureMeleeCombat.ClearMeleeHitboxDebugSnapshot();
            return;
        }

        if (!_attack.SwingAnim.IsActive || !PlayerSwingCatalog.IsCombatKind(_attack.SelectedSwing))
        {
            _creatureMeleeCombat.ClearMeleeHitboxDebugSnapshot();
            return;
        }

        var character = _characterService.GetCurrentCharacter();
        if (character is null || !character.IsActive)
            return;

        _creatureMeleeCombat.RefreshPlayerMeleeHitboxDebugPreview(
            BuildPlayerMeleeDebugRequest(character, GetArenaContext()));
    }

    internal void TickCombatServices()
    {
        if (_combatPipeline is null)
            return;

        var deltaGameSec = _combatPipeline.GameTimeService.DeltaGameTime;

        var playerCharacter = _characterService.GetCurrentCharacter();
        if (playerCharacter is not null && playerCharacter.DeathState is not null && !playerCharacter.DeathState.IsDead)
            _combatPipeline.DeathTimerService.Tick(playerCharacter, deltaGameSec);

        if (_monsterService is not null)
        {
            foreach (var m in _monsterService.Monsters)
            {
                if (m.DeathState is not null && !m.DeathState.IsDead)
                    _combatPipeline.DeathTimerService.Tick(m, deltaGameSec);
            }

            _combatPipeline.CorpseDecayService?.Update(
                _monsterService.DeadMonsters ?? (IEnumerable<CreatureEntity>)Array.Empty<CreatureEntity>());
        }

        var currentGameDay = (long)(_combatPipeline.GameTimeService.TotalGameSeconds / 86400.0);
        if (_sessionController.CurrentDigState is { } scrapDigState
            && currentGameDay > _combatPipeline.LastScrapCleanupGameDay)
        {
            _combatPipeline.LastScrapCleanupGameDay = currentGameDay;
            _combatPipeline.ScrapCleanupService?.Cleanup(scrapDigState.PlacedObjects);
        }
    }

    internal void CyclePlayerSwingForward(bool popupOpen)
    {
        if (popupOpen || _hud.IsMouseOverHud())
            return;

        _attack.SelectedSwing = PlayerSwingCatalog.GetNext(_attack.SelectedSwing);
    }

    internal void TryBeginPlayerCombatSwing(bool attackWallTile, bool underground)
    {
        TryBeginCombatSwingCore(attackWallTile, strikeHoveredDoorUnderground: underground);
    }

    /// <summary>Starts underground mining limb strike (wall contact resolved per frame).</summary>
    internal void PlayMiningLimbSwingStrike(AttackId miningAttackId)
    {
        _miningLimbWallStopPending = false;
        PlayerLimbRenderer?.PlayMiningSwingStrike(miningAttackId);
    }

    /// <summary>Limb swing for mining; <paramref name="wallImpactNormalized01"/> clamps articulated swing clip so motion stops near wall contact.</summary>
    internal void PlayMiningLimbSwingVisual(float wallImpactNormalized01, AttackId miningAttackId)
    {
        float? cap = wallImpactNormalized01 < 0.995f ? wallImpactNormalized01 : null;
        _miningLimbWallStopPending = cap.HasValue;
        PlayerLimbRenderer?.PlaySwing(miningAttackId, cap);
    }


    internal MiningSwingHandler? MiningHandler { get; set; }

    internal void TickUndergroundMiningSwing(float deltaSeconds)
    {
        MiningHandler?.TickUndergroundMiningSwing(
            deltaSeconds,
            PlayerLimbRenderer,
            _sessionController.PlayerWeaponForeshorteningScale);
    }

    /// <summary>After dig swing timer ends: clears mining limb wall freeze if applied.</summary>
    internal void FinishMiningSwingLimbAfterDigAnim(bool swingAnimIsActive)
    {
        if (!_miningLimbWallStopPending)
            return;
        if (MiningHandler?.HasActiveUndergroundSwing == true)
            return;
        if (!swingAnimIsActive)
        {
            PlayerLimbRenderer?.ClearMiningSwingWallClamp();
            _miningLimbWallStopPending = false;
        }
    }

    // ── Animation event handlers ─────────────────────────────────────────

    internal void HandlePlayerAnimationEvent(AnimationEvent evt)
    {
        switch (evt.EventId)
        {
            case AnimationEventId.SwingStart:
                _soundService?.Play(GameSoundId.PlayerSwing);
                break;

            case AnimationEventId.Impact:
                _soundService?.Play(GameSoundId.WeaponHit);
                break;

            case AnimationEventId.SwingEnd:
                break;

            case AnimationEventId.Footstep:
                _soundService?.Play(GameSoundId.PlayerFootstep);
                break;
        }
    }

    internal void HandleMonsterAnimationEvent(EntityId monsterId, AnimationEvent evt)
    {
        switch (evt.EventId)
        {
            case AnimationEventId.Impact:
                var monster = _monsterService?.Monsters.FirstOrDefault(m => m.Id == monsterId);
                if (monster is not null)
                    _soundService?.PlayAt(GameSoundId.MonsterSwing, monster.X, monster.Y);
                break;

            case AnimationEventId.Footstep:
                var footstepMonster = _monsterService?.Monsters.FirstOrDefault(m => m.Id == monsterId);
                if (footstepMonster is not null)
                    _soundService?.PlayAt(GameSoundId.MonsterFootstep, footstepMonster.X, footstepMonster.Y);
                break;
        }
    }

    // ── Callbacks used by other controllers ──────────────────────────────

    internal void OnCombatResolved(CombatHitOutcome outcome, CombatTarget target, CombatSource source) =>
        _combatPresentation.OnCombatResolved(outcome, target, source);

    internal bool TryPlayerAttackMonster(double damage) =>
        TryPlayerAttackMonsterCore(damage, GetArenaContext());

    internal bool TryPlayerAttackCorpse(double damage) =>
        TryPlayerAttackCorpseCore(damage, GetArenaContext());

    internal void RecalculatePlayerGrip()
    {
        if (PlayerLimbRenderer is null)
            return;

        var character = _characterService.GetCurrentCharacter();
        if (character is null)
        {
            PlayerLimbRenderer.UpdateGrip(null);
            return;
        }

        var weaponId = character.MainHandItemId;
        if (weaponId is null)
        {
            PlayerLimbRenderer.UpdateGrip(null);
            return;
        }

        var weapon = _characterService.GetItem(weaponId.Value);
        var grip = _gripAssessmentService.Assess(character, weapon);
        PlayerLimbRenderer.UpdateGrip(grip);
    }

    internal void ApplyMonsterAttacksToPlayer(
        IList<MonsterInstance> attackers,
        PlayerContext ctx)
    {
        if (attackers.Count == 0) return;

        var character = _characterService.GetCurrentCharacter();
        if (character is null || !character.IsActive) return;

        if (_creatureMeleeCombat is null || _monsterService is null)
            return;

        foreach (var attacker in attackers)
        {
            _soundService?.PlayAt(GameSoundId.MonsterSwing, attacker.X, attacker.Y);
            attacker.CurrentAttackId = MonsterAttackPicker.Pick(_attack.MonsterSwingRng, MonsterAttackPicker.DefaultEntries);
            attacker.ActiveMeleeAttack = new AttackMotionRunner(
                AttackMotionScripts.Get(attacker.CurrentAttackId),
                Math.Max(1e-4f, attacker.SwingDuration),
                attacker.FacingAngle,
                attacker.X,
                attacker.Y);
        }
    }

    internal void ProcessMonsterMeleeRunners(PlayerContext ctx, Func<bool>? onDeathIntercepted = null)
    {
        if (_monsterService is null || _creatureMeleeCombat is null)
            return;

        var character = _characterService.GetCurrentCharacter();
        if (character is null || !character.IsActive)
            return;

        var dt = Time.DeltaTime;
        foreach (var m in _monsterService.Monsters)
        {
            if (m.ActiveMeleeAttack is null)
                continue;

            var tick = m.ActiveMeleeAttack.Tick(dt);
            m.FacingAngle = tick.FacingRadians;
            m.X = tick.WorldXTiles;
            m.Y = tick.WorldYTiles;
            m.SwingDuration = m.ActiveMeleeAttack.TotalDurationSeconds;
            m.SwingTimer = Math.Max(0f,
                m.ActiveMeleeAttack.TotalDurationSeconds - m.ActiveMeleeAttack.ElapsedSeconds);

            if (tick.ShouldResolveHits)
            {
                var meleeResult = _creatureMeleeCombat.ResolveMonsterVsPlayer(
                    BuildMonsterMeleeAttackRequest(m, character, ctx, tick));
                ApplyMonsterMeleeStrikeFeedback(meleeResult, m, ctx, onDeathIntercepted);
            }

            if (tick.Completed)
                m.ActiveMeleeAttack = null;
        }
    }

    // ── Context resolution ───────────────────────────────────────────────

    internal bool TryGetDungeonContext(out PlayerContext ctx)
    {
        ctx = default;
        var digState = _sessionController.CurrentDigState;
        if (digState?.DungeonLayout is null) return false;

        var world = _getWorld();
        var seg = world.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        var playerAbsX = (float)(seg.SegX * segSize + world.Player.X);
        var playerAbsY = (float)(seg.SegY * segSize + world.Player.Y);
        var playerAbsZ = (long)System.Math.Round(_sessionController.ZSlice * segSize);

        var levelInfo = digState.DungeonLayout.ResolveLevelInfo(playerAbsZ);
        if (levelInfo is null) return false;
        var depthLevel = levelInfo.Value.Index;
        var currentDungeonIndex = levelInfo.Value.DungeonIndex;

        ctx = new PlayerContext(
            playerAbsX, playerAbsY, playerAbsZ,
            depthLevel, currentDungeonIndex,
            seg.SegX * segSize, seg.SegY * segSize,
            digState.Geometry, digState.Doors, digState);
        return true;
    }

    internal PlayerContext GetArenaContext()
    {
        if (TryGetDungeonContext(out var ctx))
            return ctx;

        var world = _getWorld();
        var seg = world.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        var ox = seg.SegX * segSize;
        var oy = seg.SegY * segSize;
        return new PlayerContext(
            (float)(ox + world.Player.X), (float)(oy + world.Player.Y), 0L,
            depthLevel: 0, dungeonIndex: 0,
            segOffsetX: ox, segOffsetY: oy,
            geometry: null, doors: null, digState: null);
    }

    // ── Private helpers ──────────────────────────────────────────────────

    private PlayerContext GetPlayerCombatContextResolved() => GetArenaContext();

    private PlayerMeleeAttackRequest BuildPlayerMeleeCombatRequest(Character character, in PlayerContext ctx)
    {
        float? weaponOx = null;
        float? weaponOy = null;
        if (TileRenderer is not null &&
            TileRenderer.TryGetPlayerWeaponGripWorldTiles(
                character,
                ctx.PlayerAbsX,
                ctx.PlayerAbsY,
                ctx.SegOffsetX,
                ctx.SegOffsetY,
                _sessionController.FacingAngle,
                _rendering.TileSize,
                _rendering.CameraPx,
                out var gx,
                out var gy))
        {
            weaponOx = gx;
            weaponOy = gy;
        }

        var combatAttackId = PlayerSwingCatalog.GetCombatAttackIdOrDefault(_attack.SelectedSwing);
        var script = AttackMotionScripts.Get(combatAttackId);
        AttackMotionPhase phase;
        float facing;
        float originAbsX;
        float originAbsY;
        IReadOnlyCollection<EntityId>? excluded = null;

        if (_attack.AttackRunner is not null)
        {
            phase = _attack.MotionSample.Phase;
            facing = _attack.MotionSample.FacingRadians;
            originAbsX = _attack.MotionSample.WorldXTiles;
            originAbsY = _attack.MotionSample.WorldYTiles;
            excluded = _attack.AttackRunner.AlreadyHitDefenderIds;
        }
        else
        {
            phase = script.Phases[0];
            facing = _sessionController.FacingAngle;
            originAbsX = ctx.PlayerAbsX;
            originAbsY = ctx.PlayerAbsY;
        }

        var posture = LerpPosture(phase.PostureStart, phase.PostureEnd, 0.5f);

        return new PlayerMeleeAttackRequest
        {
            Attacker = character,
            AttackerFacingRadians = facing,
            PlayerAbsX = originAbsX,
            PlayerAbsY = originAbsY,
            PlayerAbsZ = ctx.PlayerAbsZ,
            DepthLevel = ctx.DepthLevel,
            PlayerDungeonIndex = ctx.DungeonIndex,
            Geometry = ctx.Geometry,
            Doors = ctx.Doors,
            WeaponOriginWorldX = weaponOx,
            WeaponOriginWorldY = weaponOy,
            WeaponReachTiles = 0f,
            SwingShape = phase.Shape,
            ShapeGeometry = phase.Geometry,
            HeightAim = phase.HeightAim,
            Posture = posture,
            ExcludedDefenderIds = excluded,
            DropLocation = _sessionController.IsSurfaceMode
                ? PlacedLocationContext.Surface
                : PlacedLocationContext.Dungeon
        };
    }

    private PlayerMeleeAttackRequest BuildPlayerMeleeDebugRequest(Character character, in PlayerContext ctx) =>
        BuildPlayerMeleeCombatRequest(character, ctx);

    private static PostureModifier LerpPosture(PostureModifier a, PostureModifier b, float u) =>
        new(
            a.HeightLiftMetres + (b.HeightLiftMetres - a.HeightLiftMetres) * u,
            a.HeightScale + (b.HeightScale - a.HeightScale) * u);

    private void ApplyPlayerWorldPositionFromAbsolute(float absX, float absY)
    {
        var world = _getWorld();
        // Keep segment-local player coords whenever we have dungeon layout so movement,
        // EntityCollisionResolver (segOffset + local), and monster absolute coords stay aligned.
        if (_sessionController.CurrentDigState?.DungeonLayout is null)
        {
            world.Player.X = absX;
            world.Player.Y = absY;
            return;
        }

        var seg = world.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        world.Player.X = absX - seg.SegX * segSize;
        world.Player.Y = absY - seg.SegY * segSize;
    }

    private bool ApplyPlayerMeleeResolveFeedback(PlayerMeleeAttackResult melee, in PlayerContext ctx) =>
        _combatPresentation.ApplyPlayerMeleeResolveFeedback(melee, ctx);

    /// <summary>
    /// Clears cached weapon render targets and limb grip after the hand slot was cleared in Core (e.g. scrap drop).
    /// Mirrors mining unequip so the player is not drawn with a stale held texture for one frame or longer.
    /// </summary>
    private void InvalidatePlayerHeldWeaponPresentation()
    {
        TileRenderer?.InvalidateWeaponCache();
        RecalculatePlayerGrip();
    }

    private bool TryPlayerAttackMonsterCore(double damage, in PlayerContext ctx)
    {
        if (_monsterService is null || _creatureMeleeCombat is null) return false;

        var character = _characterService.GetCurrentCharacter();
        if (character is null || !character.IsActive) return false;

        var melee = _creatureMeleeCombat.ResolvePlayerVsNearestMonster(BuildPlayerMeleeCombatRequest(character, ctx));
        var consumed = ApplyPlayerMeleeResolveFeedback(melee, ctx);
        if (melee.AttackerWeaponDroppedAsScrap)
            InvalidatePlayerHeldWeaponPresentation();
        return consumed;
    }

    private bool TryPlayerAttackCorpseCore(double damage, in PlayerContext ctx)
    {
        if (_monsterService is null || damage <= 0) return false;

        var result = _monsterService.TryPlayerAttackCorpse(
            ctx.PlayerAbsX, ctx.PlayerAbsY, ctx.DepthLevel, damage);
        if (result is null) return false;

        var (screenX, screenY) = ctx.WorldToScreen(result.Value.WorldX, result.Value.WorldY, _rendering.TileSize, _rendering.CameraPx);

        var text = result.Value.WasDestroyed ? "Corpse destroyed!" : $"Hit corpse! -{result.Value.Dealt:F0}";
        _floatingTextMgr.Spawn(text, new Vector2(screenX, screenY), lifetime: 1.2f);

        if (result.Value.WasDestroyed && ctx.DigState is not null)
        {
            var corpse = result.Value.Corpse;
            var rng = new System.Random();
            var chunkCount = corpse.ResourceChunks.Count;

            foreach (var chunk in corpse.ResourceChunks.Values)
            {
                var angle = rng.NextDouble() * System.Math.PI * 2.0;
                var dist = 0.3 + rng.NextDouble() * 1.2;
                chunk.X = result.Value.WorldX + (float)(System.Math.Cos(angle) * dist);
                chunk.Y = result.Value.WorldY + (float)(System.Math.Sin(angle) * dist);
                chunk.Z = ctx.PlayerAbsZ;
                chunk.IsActive = true;
                ctx.DigState.ResourceChunks.Add(chunk);
            }

            if (chunkCount > 0)
            {
                _floatingTextMgr.Spawn($"+{chunkCount} resources dropped!",
                    new Vector2(screenX, screenY - _rendering.TileSize * 0.5f), lifetime: 1.5f);
            }

            corpse.ClearResourceChunks();
        }

        return true;
    }

    private MonsterMeleeAttackRequest BuildMonsterMeleeAttackRequest(
        MonsterInstance attacker,
        Character player,
        in PlayerContext ctx,
        in AttackMotionTickResult tick)
    {
        var posture = LerpPosture(tick.Phase.PostureStart, tick.Phase.PostureEnd, tick.PhaseLocalT);

        return new MonsterMeleeAttackRequest
        {
            Attacker = attacker,
            AttackerFacingRadians = tick.FacingRadians,
            Player = player,
            DefenderFacingRadians = _sessionController.FacingAngle,
            PlayerAbsX = ctx.PlayerAbsX,
            PlayerAbsY = ctx.PlayerAbsY,
            PlayerAbsZ = ctx.PlayerAbsZ,
            DepthLevel = ctx.DepthLevel,
            PlayerDungeonIndex = ctx.DungeonIndex,
            Geometry = ctx.Geometry,
            Doors = ctx.Doors,
            WeaponReachTiles = 0f,
            SwingShape = tick.SwingShape,
            ShapeGeometry = tick.ShapeGeometry,
            HeightAim = tick.Phase.HeightAim,
            Posture = posture,
            DropLocation = _sessionController.IsSurfaceMode
                ? PlacedLocationContext.Surface
                : PlacedLocationContext.Dungeon
        };
    }

    private void ApplyMonsterMeleeStrikeFeedback(
        MonsterMeleeAttackResult meleeResult,
        MonsterInstance attacker,
        in PlayerContext ctx,
        Func<bool>? onDeathIntercepted) =>
        _combatPresentation.ApplyMonsterMeleeStrikeFeedback(meleeResult, attacker, ctx, onDeathIntercepted);

    /// <summary>
    /// Starts a combat swing (motion runner + presentation). Returns <c>false</c> if mining mode, busy, or stamina blocked.
    /// </summary>
    private bool TryBeginCombatSwingCore(bool attackWallTile, bool strikeHoveredDoorUnderground)
    {
        if (!CanBeginSwing(out var character))
            return false;

        _sessionController.ConsumeStaminaForPlayerMelee();
        if (_sessionController.CurrentStaminaZone == StaminaZone.Spent)
        {
            _floatingTextMgr.Spawn("Attacks weakened!",
                new Vector2(Screen.Width * 0.5f, Screen.Height * 0.42f), lifetime: 1.0f, driftLeft: false);
        }

        var damage = character.BaseDamage * _sessionController.GetMeleeDamageMultiplier();
        var clampedAtkSpd = MathF.Max(_sessionController.GetPlayerInjuryAttackSpeedMultiplier(), 0.1f);
        _attack.RecoveryRemaining = PlayerMeleeBaseRecoverySeconds / clampedAtkSpd;

        var attackId = PlayerSwingCatalog.GetCombatAttackIdOrDefault(_attack.SelectedSwing);
        var hands = Math.Max(1, PlayerLimbRenderer?.ParticipatingHandSideIndexes.Count ?? 1);
        var swingDuration = SwingMotionDuration.ComputeTotalSeconds(attackId, hands, dualWieldExtraHands: hands > 1)
            / clampedAtkSpd;

        var swingCtx = GetArenaContext();
        LaunchSwing(attackId, swingDuration, swingCtx);

        // ── Immediate swing-start hits ───────────────────────────────────
        if (attackWallTile)
            AttackWallTile((float)damage);

        TryPlayerAttackCorpseCore(damage, swingCtx);
        if (strikeHoveredDoorUnderground)
            _tryAttackHoveredDoor(damage);

        return true;
    }

    /// <summary>
    /// Returns <c>true</c> when all preconditions for starting a swing are satisfied.
    /// Outputs the active character. Spawns "Weapon broken!" feedback and returns <c>false</c>
    /// if the held weapon is not usable for melee.
    /// </summary>
    private bool CanBeginSwing(out Character character)
    {
        character = null!;

        if (!PlayerSwingCatalog.IsCombatKind(_attack.SelectedSwing))
            return false;
        if (_attack.AttackRunner is not null)
            return false;
        if (_attack.RecoveryRemaining > 0f)
            return false;

        var c = _characterService.GetCurrentCharacter();
        if (c is null || !c.IsActive)
            return false;

        if (!PlayerMeleeSwingEligibility.HasWeaponOrNaturalAttack(c, _naturalMeleeSource))
        {
            ShowNoWeaponForCombatMessage();
            return false;
        }

        if (c.MainHandItemId is { } weaponId)
        {
            var weapon = _characterService.GetItem(weaponId);
            if (weapon is not null && !WeaponMeleeUsability.IsWeaponUsableForMelee(weapon))
            {
                _floatingTextMgr.Spawn("Weapon broken!",
                    new Vector2(Screen.Width * 0.5f, Screen.Height * 0.42f), lifetime: 1.0f, driftLeft: false);
                return false;
            }
        }

        character = c;
        return true;
    }

    private void ShowNoWeaponForCombatMessage()
    {
        if (_noWeaponMessageCooldown > 0f)
            return;

        _noWeaponMessageCooldown = 1.5f;
        _floatingTextMgr.Spawn("No weapon equipped",
            new Vector2(Screen.Width * 0.5f, Screen.Height * 0.4f), lifetime: 1.5f, driftLeft: false);
    }

    internal void TickNoWeaponMessageCooldown(float deltaTime)
    {
        if (_noWeaponMessageCooldown > 0f)
            _noWeaponMessageCooldown -= deltaTime;
    }

    /// <summary>
    /// Creates the attack motion runner, seeds its first tick, and activates visual and audio feedback.
    /// </summary>
    private void LaunchSwing(AttackId attackId, float swingDuration, in PlayerContext swingCtx)
    {
        _attack.AttackRunner = new AttackMotionRunner(
            AttackMotionScripts.Get(attackId),
            swingDuration,
            _sessionController.FacingAngle,
            swingCtx.PlayerAbsX,
            swingCtx.PlayerAbsY);
        _attack.MotionSample = _attack.AttackRunner.Tick(0f);

        _attack.SwingAnim.Activate(swingDuration, attackId);
        PlayerLimbRenderer?.PlaySwing(attackId);
        _soundService?.Play(GameSoundId.PlayerSwing);
    }

    private void AttackWallTile(float damage)
    {
        if (_rendering.HoverTile is { } target)
            _sessionController.TryAttackAt(target.X, target.Y, damage);
        else
            _sessionController.TryAttack(damage);
    }
}
