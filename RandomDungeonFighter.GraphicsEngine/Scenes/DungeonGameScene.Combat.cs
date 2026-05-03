using Microsoft.Xna.Framework;
using Nez;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Combat.Motion;
using RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Sound;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.GraphicsEngine.Rendering;
using System;
using System.Collections.Generic;

namespace RandomDungeonFighter.GraphicsEngine.Scenes;

public sealed partial class DungeonGameScene
{
    // -----------------------------------------------------------------------
    //  Player melee: request building, motion, and feedback
    // -----------------------------------------------------------------------

    private PlayerMeleeAttackRequest BuildPlayerMeleeCombatRequest(Character character, in PlayerContext ctx)
    {
        float? weaponOx = null;
        float? weaponOy = null;
        if (_tileRenderer is not null &&
            _tileRenderer.TryGetPlayerWeaponGripWorldTiles(
                character,
                ctx.PlayerAbsX,
                ctx.PlayerAbsY,
                ctx.SegOffsetX,
                ctx.SegOffsetY,
                _sessionController.FacingAngle,
                _tileSize,
                _cameraPx,
                out var gx,
                out var gy))
        {
            weaponOx = gx;
            weaponOy = gy;
        }

        var script = AttackMotionScripts.Get(_playerSelectedAttackId);
        AttackMotionPhase phase;
        float facing;
        float originAbsX;
        float originAbsY;
        IReadOnlyCollection<EntityId>? excluded = null;

        if (_playerAttackRunner is not null)
        {
            phase = _playerMeleeMotionSample.Phase;
            facing = _playerMeleeMotionSample.FacingRadians;
            originAbsX = _playerMeleeMotionSample.WorldXTiles;
            originAbsY = _playerMeleeMotionSample.WorldYTiles;
            excluded = _playerAttackRunner.AlreadyHitDefenderIds;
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
            ExcludedDefenderIds = excluded
        };
    }

    private static PostureModifier LerpPosture(PostureModifier a, PostureModifier b, float u) =>
        new(
            a.HeightLiftMetres + (b.HeightLiftMetres - a.HeightLiftMetres) * u,
            a.HeightScale + (b.HeightScale - a.HeightScale) * u);

    private PlayerMeleeAttackRequest BuildPlayerMeleeDebugRequest(Character character, in PlayerContext ctx) =>
        BuildPlayerMeleeCombatRequest(character, ctx);

    private void ApplyPlayerWorldPositionFromAbsolute(float absX, float absY)
    {
        if (IsArenaMode || _sessionController.CurrentDigState?.DungeonLayout is null)
        {
            _world.Player.X = absX;
            _world.Player.Y = absY;
            return;
        }

        var seg = _world.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        _world.Player.X = absX - seg.SegX * segSize;
        _world.Player.Y = absY - seg.SegY * segSize;
    }

    private PlayerContext GetPlayerCombatContextResolved()
    {
        if (IsArenaMode)
            return GetArenaContext();
        if (TryGetDungeonContext(out var ctx))
            return ctx;
        return GetArenaContext();
    }

    private void ProcessPlayerAttackMotion(float dt)
    {
        if (_playerAttackRunner is null || _creatureMeleeCombat is null)
            return;

        var character = _characterService.GetCurrentCharacter();
        if (character is null || !character.IsActive)
        {
            _playerAttackRunner = null;
            return;
        }

        var tick = _playerAttackRunner.Tick(dt);
        _playerMeleeMotionSample = tick;

        _sessionController.FacingAngle = tick.FacingRadians;
        ApplyPlayerWorldPositionFromAbsolute(tick.WorldXTiles, tick.WorldYTiles);

        var ctx = GetPlayerCombatContextResolved();

        if (tick.ShouldResolveHits)
        {
            var melee = _creatureMeleeCombat.ResolvePlayerVsNearestMonster(
                BuildPlayerMeleeCombatRequest(character, ctx));
            foreach (var id in melee.NewlyHitDefenderIds)
                _playerAttackRunner.AlreadyHitDefenderIds.Add(id);
            ApplyPlayerMeleeResolveFeedback(melee, ctx);
        }

        if (tick.Completed)
        {
            _playerAttackRunner.GetCompletionFacingPosition(out var face, out var wx, out var wy);
            _sessionController.FacingAngle = face;
            ApplyPlayerWorldPositionFromAbsolute(wx, wy);
            _playerAttackRunner = null;
        }
    }

    /// <summary>Audio/VFX for player vs monsters resolve (also used by mining attacks).</summary>
    private bool ApplyPlayerMeleeResolveFeedback(PlayerMeleeAttackResult melee, in PlayerContext ctx)
    {
        if (!melee.ConsumedSwingAtTarget &&
            melee.Kind is MeleeStrikeOutcomeKind.NoTargetInRange or MeleeStrikeOutcomeKind.LineOfSightBlocked)
            return false;

        var outcomes = melee.TargetOutcomes;
        if (outcomes.Count == 0 && melee.Monster is not null)
        {
            outcomes = new List<PlayerMeleeTargetOutcome>
            {
                new PlayerMeleeTargetOutcome
                {
                    Monster = melee.Monster,
                    Kind = melee.Kind,
                    ContactedWeaponPartId = melee.ContactedWeaponPartId,
                    FeedbackDamage = melee.FeedbackDamage,
                    FeedbackWorldX = melee.FeedbackWorldX,
                    FeedbackWorldY = melee.FeedbackWorldY,
                    HitOutcome = melee.HitOutcome,
                    SeveredParts = melee.SeveredParts
                }
            };
        }

        for (var i = 0; i < outcomes.Count; i++)
        {
            var outcome = outcomes[i];
            var (screenX, screenY) = ctx.WorldToScreen(outcome.FeedbackWorldX, outcome.FeedbackWorldY, _tileSize, _cameraPx);

            switch (outcome.Kind)
            {
                case MeleeStrikeOutcomeKind.PreRollMiss:
                case MeleeStrikeOutcomeKind.StrikeResolvedNoContact:
                    _soundService?.PlayAt(GameSoundId.WeaponMiss, outcome.FeedbackWorldX, outcome.FeedbackWorldY);
                    _floatingTextMgr.Spawn("Miss!", new Vector2(screenX, screenY), lifetime: 1.0f);
                    break;
                case MeleeStrikeOutcomeKind.LandedNoDamage:
                    _soundService?.PlayAt(GameSoundId.WeaponHit, outcome.FeedbackWorldX, outcome.FeedbackWorldY);
                    _floatingTextMgr.Spawn("Blocked!", new Vector2(screenX, screenY), lifetime: 1.0f);
                    break;
                case MeleeStrikeOutcomeKind.Damaged:
                case MeleeStrikeOutcomeKind.Severed:
                case MeleeStrikeOutcomeKind.Killed:
                    _soundService?.PlayAt(GameSoundId.WeaponHit, outcome.FeedbackWorldX, outcome.FeedbackWorldY);
                    _soundService?.PlayAt(GameSoundId.MonsterDamage, outcome.FeedbackWorldX, outcome.FeedbackWorldY);
                    if (outcome.FeedbackDamage > 0)
                        _floatingTextMgr.Spawn($"Hit! -{outcome.FeedbackDamage:F0}", new Vector2(screenX, screenY), lifetime: 1.2f);
                    else if (outcome.Kind == MeleeStrikeOutcomeKind.Severed)
                        _floatingTextMgr.Spawn("Severed!", new Vector2(screenX, screenY), lifetime: 1.3f);
                    else if (outcome.Kind == MeleeStrikeOutcomeKind.Killed)
                        _floatingTextMgr.Spawn("Killed!", new Vector2(screenX, screenY), lifetime: 1.3f);
                    break;
                default:
                    continue;
            }

            if (outcome.SeveredParts is not { Count: > 0 } severed)
                continue;

            var dirX = outcome.FeedbackWorldX - ctx.PlayerAbsX;
            var dirY = outcome.FeedbackWorldY - ctx.PlayerAbsY;
            var dirLen = MathF.Sqrt(dirX * dirX + dirY * dirY);
            if (dirLen > 0.01f) { dirX /= dirLen; dirY /= dirLen; }
            else { dirX = 1f; dirY = 0f; }

            foreach (var limb in severed)
            {
                _severedLimbMgr.Spawn(
                    screenX, screenY,
                    limb.PartType, limb.Mass, limb.DamageDealt,
                    dirX, dirY,
                    outcome.FeedbackWorldX, outcome.FeedbackWorldY,
                    ctx.DepthLevel, outcome.Monster.DungeonIndex,
                    _tileSize,
                    limb.SpeciesId,
                    limb.BloodVolumeLitres,
                    limb.BloodColorPacked);

                _floatingTextMgr.Spawn($"{limb.PartType} severed!",
                    new Vector2(screenX, screenY - 20f), lifetime: 1.5f);
            }
        }

        return true;
    }

    // -----------------------------------------------------------------------
    //  Combat pipeline event
    // -----------------------------------------------------------------------

    private void OnCombatResolved(CombatHitOutcome outcome, CombatTarget target, CombatSource source)
    {
        var character = _characterService.GetCurrentCharacter();
        if (character is null)
            return;

        if (target.Target.Id == character.Id)
        {
            _lastPlayerCombatOutcome = outcome;
        }
    }

    // -----------------------------------------------------------------------
    //  Free-roam player melee (click-to-attack path)
    // -----------------------------------------------------------------------

    /// <summary>
    /// Free-roam left-click melee (not underground/surface dig mode): enforces recovery time,
    /// stamina, and uses injury attack speed for cadence and swing length only — not damage.
    /// </summary>
    private void ProcessFreeRoamPlayerMelee()
    {
        if (_playerMeleeRecoveryRemaining > 0f)
            return;
        if (!_sessionController.TryConsumeStaminaForPlayerMelee())
        {
            _floatingTextMgr.Spawn("Too exhausted!",
                new Vector2(Screen.Width * 0.5f, Screen.Height * 0.42f), lifetime: 1.0f, driftLeft: false);
            return;
        }

        var character = _characterService.GetCurrentCharacter();
        var damage = (float)(character?.BaseDamage ?? 10f);
        var atkSpd = _sessionController.GetPlayerInjuryAttackSpeedMultiplier();
        _playerMeleeRecoveryRemaining = PlayerMeleeBaseRecoverySeconds / MathF.Max(atkSpd, 0.1f);

        _soundService?.Play(GameSoundId.PlayerSwing);

        if (_hoverTile is { } target)
            _sessionController.TryAttackAt(target.X, target.Y, damage);
        else
            _sessionController.TryAttack(damage);

        var hands = Math.Max(1, _playerLimbRenderer?.ParticipatingHandSideIndexes.Count ?? 1);
        var dualExtra = hands > 1;
        var swingVis = SwingMotionDuration.ComputeTotalSeconds(_playerSelectedAttackId, hands, dualExtra)
            / MathF.Max(atkSpd, 0.1f);

        float startFacing = _sessionController.FacingAngle;
        float startAbsX;
        float startAbsY;
        if (IsArenaMode)
        {
            startAbsX = (float)_world.Player.X;
            startAbsY = (float)_world.Player.Y;
        }
        else if (TryGetDungeonContext(out var dctx))
        {
            startAbsX = dctx.PlayerAbsX;
            startAbsY = dctx.PlayerAbsY;
        }
        else
        {
            startAbsX = (float)_world.Player.X;
            startAbsY = (float)_world.Player.Y;
        }

        _playerAttackRunner = new AttackMotionRunner(
            AttackMotionScripts.Get(_playerSelectedAttackId),
            swingVis,
            startFacing,
            startAbsX,
            startAbsY);
        _playerMeleeMotionSample = _playerAttackRunner.Tick(0f);

        _swingAnim.Activate(swingVis, _playerSelectedAttackId);
        _playerLimbRenderer?.PlaySwing(_playerSelectedAttackId);

        // Living targets resolve during AttackMotionRunner ticks; corpses stay instant.
        if (IsArenaMode)
            TryPlayerAttackCorpseCore(damage, GetArenaContext());
        else if (TryGetDungeonContext(out var dungeonCtx))
            TryPlayerAttackCorpseCore(damage, dungeonCtx);
        else
            TryPlayerAttackCorpseCore(damage, GetArenaContext());
    }

    /// <summary>
    /// Attempts a player melee attack on the nearest alive monster.
    /// Delegates combat to Core; applies sound and floating text.
    /// </summary>
    private bool TryPlayerAttackMonster(double damage)
    {
        if (IsArenaMode)
            return TryPlayerAttackMonsterCore(damage, GetArenaContext());

        if (!TryGetDungeonContext(out var ctx)) return false;
        return TryPlayerAttackMonsterCore(damage, ctx);
    }

    /// <summary>
    /// Attempts a player melee attack on the nearest attackable dead monster.
    /// Delegates combat to Core; applies floating text.
    /// When a corpse is destroyed, scatters its carried resource chunks
    /// onto the floor around the corpse position.
    /// </summary>
    private bool TryPlayerAttackCorpse(double damage)
    {
        if (IsArenaMode)
            return TryPlayerAttackCorpseCore(damage, GetArenaContext());

        if (!TryGetDungeonContext(out var ctx)) return false;
        return TryPlayerAttackCorpseCore(damage, ctx);
    }

    // -----------------------------------------------------------------------
    //  Dungeon/arena context resolution
    // -----------------------------------------------------------------------

    /// <summary>
    /// Builds a <see cref="PlayerContext"/> for the current dungeon session.
    /// Returns false (and leaves ctx default) when prerequisites are not met.
    /// </summary>
    private bool TryGetDungeonContext(out PlayerContext ctx)
    {
        ctx = default;
        var digState = _sessionController.CurrentDigState;
        if (digState?.DungeonLayout is null) return false;

        var seg = _world.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        var playerAbsX = (float)(seg.SegX * segSize + _world.Player.X);
        var playerAbsY = (float)(seg.SegY * segSize + _world.Player.Y);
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

    /// <summary>
    /// Builds a <see cref="PlayerContext"/> for arena mode.
    /// Player coords are direct (no segment offset).
    /// </summary>
    private PlayerContext GetArenaContext() =>
        new PlayerContext(
            (float)_world.Player.X, (float)_world.Player.Y, 0L,
            depthLevel: 0, dungeonIndex: 0,
            segOffsetX: 0, segOffsetY: 0,
            _arenaGeometry, doors: null, digState: null);

    // -----------------------------------------------------------------------
    //  Monster melee: attack initiation, runners, and feedback
    // -----------------------------------------------------------------------

    /// <summary>
    /// Starts Core-driven monster melee motion for AI-initiated attacks.
    /// Per-frame resolve runs in <see cref="ProcessMonsterMeleeRunners"/>.
    /// </summary>
    private void ApplyMonsterAttacksToPlayer(
        System.Collections.Generic.IList<MonsterInstance> attackers,
        in PlayerContext ctx)
    {
        if (attackers.Count == 0) return;

        var character = _characterService.GetCurrentCharacter();
        if (character is null || !character.IsActive) return;

        if (_creatureMeleeCombat is null || _monsterService is null)
            return;

        foreach (var attacker in attackers)
        {
            _soundService?.PlayAt(GameSoundId.MonsterSwing, attacker.X, attacker.Y);
            attacker.CurrentAttackId = MonsterAttackPicker.Pick(_monsterSwingRng, MonsterAttackPicker.DefaultEntries);
            attacker.ActiveMeleeAttack = new AttackMotionRunner(
                AttackMotionScripts.Get(attacker.CurrentAttackId),
                Math.Max(1e-4f, attacker.SwingDuration),
                attacker.FacingAngle,
                attacker.X,
                attacker.Y);
        }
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
            Posture = posture
        };
    }

    private void ProcessMonsterMeleeRunners(in PlayerContext ctx, Func<bool>? onDeathIntercepted = null)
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

    private void ApplyMonsterMeleeStrikeFeedback(
        MonsterMeleeAttackResult meleeResult,
        MonsterInstance attacker,
        in PlayerContext ctx,
        Func<bool>? onDeathIntercepted)
    {
        var character = _characterService.GetCurrentCharacter();
        if (character is null || !character.IsActive)
            return;

        var (screenX, screenY) = ctx.WorldToScreen(meleeResult.FeedbackWorldX, meleeResult.FeedbackWorldY,
            _tileSize, _cameraPx);

        switch (meleeResult.Kind)
        {
            case MeleeStrikeOutcomeKind.PreRollMiss:
            case MeleeStrikeOutcomeKind.StrikeResolvedNoContact:
                _soundService?.PlayAt(GameSoundId.WeaponMiss, meleeResult.FeedbackWorldX, meleeResult.FeedbackWorldY);
                _floatingTextMgr.Spawn("Miss!", new Vector2(screenX, screenY), lifetime: 1.0f);
                break;
            case MeleeStrikeOutcomeKind.LineOfSightBlocked:
                break;
            case MeleeStrikeOutcomeKind.NoTargetInRange:
                break;
            case MeleeStrikeOutcomeKind.LandedNoDamage:
                _soundService?.PlayAt(GameSoundId.WeaponHit, meleeResult.FeedbackWorldX, meleeResult.FeedbackWorldY);
                _floatingTextMgr.Spawn("Blocked!", new Vector2(screenX, screenY), lifetime: 1.0f);
                break;
            default:
                _soundService?.PlayAt(GameSoundId.WeaponHit, meleeResult.FeedbackWorldX, meleeResult.FeedbackWorldY);
                _soundService?.PlayAt(GameSoundId.PlayerDamage, meleeResult.FeedbackWorldX, meleeResult.FeedbackWorldY);
                if (meleeResult.FeedbackDamage > 0)
                    _floatingTextMgr.Spawn($"-{meleeResult.FeedbackDamage:F0}", new Vector2(screenX, screenY), lifetime: 1.2f);
                else if (meleeResult.Kind == MeleeStrikeOutcomeKind.Severed)
                    _floatingTextMgr.Spawn("Severed!", new Vector2(screenX, screenY), lifetime: 1.3f);
                else if (meleeResult.Kind == MeleeStrikeOutcomeKind.Killed)
                    _floatingTextMgr.Spawn("Killed!", new Vector2(screenX, screenY), lifetime: 1.3f);
                break;
        }

        if (MathF.Abs(meleeResult.KnockbackDeltaX) > 0.0001f || MathF.Abs(meleeResult.KnockbackDeltaY) > 0.0001f)
        {
            var newPx = _world.Player.X + meleeResult.KnockbackDeltaX;
            var newPy = _world.Player.Y + meleeResult.KnockbackDeltaY;
            if (_world.IsWalkable(newPx, newPy))
            {
                _world.Player.X = newPx;
                _world.Player.Y = newPy;
            }
        }

        if (meleeResult.SeveredParts is { Count: > 0 } severed)
        {
            var dirX = meleeResult.FeedbackWorldX - attacker.X;
            var dirY = meleeResult.FeedbackWorldY - attacker.Y;
            var dirLen = MathF.Sqrt(dirX * dirX + dirY * dirY);
            if (dirLen > 0.01f) { dirX /= dirLen; dirY /= dirLen; }
            else { dirX = 1f; dirY = 0f; }

            foreach (var limb in severed)
            {
                _severedLimbMgr.Spawn(
                    screenX, screenY,
                    limb.PartType, limb.Mass, limb.DamageDealt,
                    dirX, dirY,
                    meleeResult.FeedbackWorldX, meleeResult.FeedbackWorldY,
                    ctx.DepthLevel, ctx.DungeonIndex,
                    _tileSize,
                    limb.SpeciesId,
                    limb.BloodVolumeLitres,
                    limb.BloodColorPacked);
                _floatingTextMgr.Spawn($"{limb.PartType} severed!",
                    new Vector2(screenX, screenY - 20f), lifetime: 1.5f);
            }
        }

        if ((character.IsDead || character.Health <= 0f) && onDeathIntercepted?.Invoke() == true)
            return;
    }

    /// <summary>
    /// Shared player-attacks-monster logic for both dungeon and arena.
    /// Resolves the hit via Core, plays audio, spawns floating text and severed-limb particles.
    /// </summary>
    private bool TryPlayerAttackMonsterCore(double damage, in PlayerContext ctx)
    {
        if (_monsterService is null || _creatureMeleeCombat is null) return false;

        var character = _characterService.GetCurrentCharacter();
        if (character is null || !character.IsActive) return false;

        var melee = _creatureMeleeCombat.ResolvePlayerVsNearestMonster(BuildPlayerMeleeCombatRequest(character, ctx));
        return ApplyPlayerMeleeResolveFeedback(melee, ctx);
    }

    /// <summary>
    /// Shared player-attacks-corpse logic for both dungeon and arena.
    /// In dungeon mode, destroyed corpses scatter resource chunks onto the floor.
    /// </summary>
    private bool TryPlayerAttackCorpseCore(double damage, in PlayerContext ctx)
    {
        if (_monsterService is null || damage <= 0) return false;

        var result = _monsterService.TryPlayerAttackCorpse(
            ctx.PlayerAbsX, ctx.PlayerAbsY, ctx.DepthLevel, damage);
        if (result is null) return false;

        var (screenX, screenY) = ctx.WorldToScreen(result.Value.WorldX, result.Value.WorldY, _tileSize, _cameraPx);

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
                    new Vector2(screenX, screenY - _tileSize * 0.5f), lifetime: 1.5f);
            }

            corpse.ClearResourceChunks();
        }

        return true;
    }

    // -----------------------------------------------------------------------
    //  Grip / animation integration
    // -----------------------------------------------------------------------

    /// <summary>
    /// Recomputes the player's weapon grip from current held weapon and creature stats,
    /// then pushes the result to the articulated renderer. Call whenever the equipped
    /// weapon changes (equip, unequip, pickup, weapon break).
    /// </summary>
    private void RecalculatePlayerGrip()
    {
        if (_playerLimbRenderer is null)
            return;

        var character = _characterService.GetCurrentCharacter();
        if (character is null)
        {
            _playerLimbRenderer.UpdateGrip(null);
            return;
        }

        var weaponId = character.MainHandItemId;
        if (weaponId is null)
        {
            _playerLimbRenderer.UpdateGrip(null);
            return;
        }

        var weapon = _characterService.GetItem(weaponId.Value);
        var grip = _gripAssessmentService.Assess(character, weapon);
        _playerLimbRenderer.UpdateGrip(grip);
    }
}
