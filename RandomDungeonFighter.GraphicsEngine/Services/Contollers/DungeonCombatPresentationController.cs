using Microsoft.Xna.Framework;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;
using RandomDungeonFighter.CoreGameEngine.Sound;
using RandomDungeonFighter.GraphicsEngine.Rendering;
using RandomDungeonFighter.GraphicsEngine.Services.Rendering;
using System;
using System.Collections.Generic;

namespace RandomDungeonFighter.GraphicsEngine.Scenes;

/// <summary>
/// Owns combat presentation feedback for <see cref="DungeonGameScene"/>:
/// floating text, sounds, severed-limb particles, knockback, and combat-outcome HUD updates.
/// </summary>
internal sealed class DungeonCombatPresentationController
{
    // ── Constants ─────────────────────────────────────────────────────────

    /// <summary>Duration in seconds that a hit floating text remains visible.</summary>
    internal const float HitTextLifetime = 1.2f;

    /// <summary>Duration in seconds that a sever/kill floating text remains visible.</summary>
    internal const float SeverKillTextLifetime = 1.3f;

    /// <summary>Duration in seconds that a miss/blocked floating text remains visible.</summary>
    internal const float MissTextLifetime = 1.0f;

    // ── Dependencies ──────────────────────────────────────────────────────

    private readonly CharacterService _characterService;
    private readonly ISoundService? _soundService;
    private readonly FloatingTextManager _floatingTextMgr;
    private readonly SeveredLimbManager _severedLimbMgr;
    private readonly Func<float> _getTileSize;
    private readonly Func<float> _getCreatureSpriteScale;
    private readonly Func<Vector2> _getCameraPx;

    /// <summary>
    /// Attempts to apply knockback to the player.
    /// Receives world-delta X and Y; should check walkability before applying.
    /// </summary>
    private readonly Action<float, float> _applyPlayerKnockback;

    /// <summary>Notifies the HUD of the last combat outcome received by the player.</summary>
    private readonly Action<CombatHitOutcome> _setLastPlayerCombatOutcome;

    internal DungeonCombatPresentationController(
        CharacterService characterService,
        ISoundService? soundService,
        FloatingTextManager floatingTextMgr,
        SeveredLimbManager severedLimbMgr,
        Func<float> getTileSize,
        Func<float> getCreatureSpriteScale,
        Func<Vector2> getCameraPx,
        Action<float, float> applyPlayerKnockback,
        Action<CombatHitOutcome> setLastPlayerCombatOutcome)
    {
        _characterService = characterService;
        _soundService = soundService;
        _floatingTextMgr = floatingTextMgr;
        _severedLimbMgr = severedLimbMgr;
        _getTileSize = getTileSize;
        _getCreatureSpriteScale = getCreatureSpriteScale;
        _getCameraPx = getCameraPx;
        _applyPlayerKnockback = applyPlayerKnockback;
        _setLastPlayerCombatOutcome = setLastPlayerCombatOutcome;
    }

    // ── Player feedback ──────────────────────────────────────────────────

    /// <summary>
    /// Plays audio and spawns floating text / severed-limb particles for a player-vs-monster hit result.
    /// Returns <c>false</c> if the swing was not consumed or had no target in range.
    /// </summary>
    internal bool ApplyPlayerMeleeResolveFeedback(PlayerMeleeAttackResult melee, in PlayerContext ctx)
    {
        var tileSize = _getTileSize();
        var cameraPx = _getCameraPx();

        if (melee.Kind == MeleeStrikeOutcomeKind.WeaponBroken)
        {
            var (sx, sy) = ctx.WorldToScreen(ctx.PlayerAbsX, ctx.PlayerAbsY, tileSize, cameraPx);
            _floatingTextMgr.Spawn("Weapon broken!", new Vector2(sx, sy), lifetime: MissTextLifetime);
            return false;
        }

        if (melee.AttackerWeaponDroppedAsScrap)
        {
            var (sx, sy) = ctx.WorldToScreen(ctx.PlayerAbsX, ctx.PlayerAbsY, tileSize, cameraPx);
            _floatingTextMgr.Spawn("Weapon shattered!", new Vector2(sx, sy), lifetime: HitTextLifetime);
        }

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
            var (screenX, screenY) = ctx.WorldToScreen(outcome.FeedbackWorldX, outcome.FeedbackWorldY, tileSize, cameraPx);

            switch (outcome.Kind)
            {
                case MeleeStrikeOutcomeKind.PreRollMiss:
                case MeleeStrikeOutcomeKind.StrikeResolvedNoContact:
                    _soundService?.PlayAt(GameSoundId.WeaponMiss, outcome.FeedbackWorldX, outcome.FeedbackWorldY);
                    _floatingTextMgr.Spawn("Miss!", new Vector2(screenX, screenY), lifetime: MissTextLifetime);
                    break;
                case MeleeStrikeOutcomeKind.LandedNoDamage:
                    _soundService?.PlayAt(GameSoundId.WeaponHit, outcome.FeedbackWorldX, outcome.FeedbackWorldY);
                    _floatingTextMgr.Spawn("Blocked!", new Vector2(screenX, screenY), lifetime: MissTextLifetime);
                    break;
                case MeleeStrikeOutcomeKind.Damaged:
                case MeleeStrikeOutcomeKind.Severed:
                case MeleeStrikeOutcomeKind.Killed:
                    _soundService?.PlayAt(GameSoundId.WeaponHit, outcome.FeedbackWorldX, outcome.FeedbackWorldY);
                    _soundService?.PlayAt(GameSoundId.MonsterDamage, outcome.FeedbackWorldX, outcome.FeedbackWorldY);
                    if (outcome.FeedbackDamage > 0)
                        _floatingTextMgr.Spawn($"Hit! -{outcome.FeedbackDamage:F0}", new Vector2(screenX, screenY), lifetime: HitTextLifetime);
                    else if (outcome.Kind == MeleeStrikeOutcomeKind.Severed)
                        _floatingTextMgr.Spawn("Severed!", new Vector2(screenX, screenY), lifetime: SeverKillTextLifetime);
                    else if (outcome.Kind == MeleeStrikeOutcomeKind.Killed)
                        _floatingTextMgr.Spawn("Killed!", new Vector2(screenX, screenY), lifetime: SeverKillTextLifetime);
                    break;
                default:
                    continue;
            }

            if (outcome.SeveredParts is not { Count: > 0 } severed)
                continue;

            var dirX = outcome.FeedbackWorldX - ctx.PlayerAbsX;
            var dirY = outcome.FeedbackWorldY - ctx.PlayerAbsY;
            NormaliseDirection(ref dirX, ref dirY);

            foreach (var limb in severed)
            {
                _severedLimbMgr.Spawn(
                    screenX, screenY,
                    limb.PartType, limb.Mass, limb.DamageDealt,
                    dirX, dirY,
                    outcome.FeedbackWorldX, outcome.FeedbackWorldY,
                    ctx.DepthLevel, outcome.Monster.DungeonIndex,
                    tileSize,
                    limb.SpeciesId,
                    limb.PrimaryMaterialId,
                    limb.BloodVolumeLitres,
                    limb.BloodColorPacked,
                    _getCreatureSpriteScale());

                _floatingTextMgr.Spawn($"{limb.PartType} severed!",
                    new Vector2(screenX, screenY - 20f), lifetime: SeverKillTextLifetime + 0.2f);
            }
        }

        return true;
    }

    // ── Monster feedback ─────────────────────────────────────────────────

    /// <summary>
    /// Plays audio and spawns floating text / severed-limb particles for a monster-vs-player hit result.
    /// Applies knockback to the player if the result includes non-zero delta.
    /// </summary>
    internal void ApplyMonsterMeleeStrikeFeedback(
        MonsterMeleeAttackResult meleeResult,
        MonsterInstance attacker,
        in PlayerContext ctx,
        Func<bool>? onDeathIntercepted)
    {
        var character = _characterService.GetCurrentCharacter();
        if (character is null || !character.IsActive)
            return;

        var tileSize = _getTileSize();
        var cameraPx = _getCameraPx();
        var (screenX, screenY) = ctx.WorldToScreen(meleeResult.FeedbackWorldX, meleeResult.FeedbackWorldY, tileSize, cameraPx);

        switch (meleeResult.Kind)
        {
            case MeleeStrikeOutcomeKind.PreRollMiss:
            case MeleeStrikeOutcomeKind.StrikeResolvedNoContact:
                _soundService?.PlayAt(GameSoundId.WeaponMiss, meleeResult.FeedbackWorldX, meleeResult.FeedbackWorldY);
                _floatingTextMgr.Spawn("Miss!", new Vector2(screenX, screenY), lifetime: MissTextLifetime);
                break;
            case MeleeStrikeOutcomeKind.LineOfSightBlocked:
                break;
            case MeleeStrikeOutcomeKind.NoTargetInRange:
                break;
            case MeleeStrikeOutcomeKind.WeaponBroken:
                break;
            case MeleeStrikeOutcomeKind.LandedNoDamage:
                _soundService?.PlayAt(GameSoundId.WeaponHit, meleeResult.FeedbackWorldX, meleeResult.FeedbackWorldY);
                _floatingTextMgr.Spawn("Blocked!", new Vector2(screenX, screenY), lifetime: MissTextLifetime);
                break;
            default:
                _soundService?.PlayAt(GameSoundId.WeaponHit, meleeResult.FeedbackWorldX, meleeResult.FeedbackWorldY);
                _soundService?.PlayAt(GameSoundId.PlayerDamage, meleeResult.FeedbackWorldX, meleeResult.FeedbackWorldY);
                if (meleeResult.FeedbackDamage > 0)
                    _floatingTextMgr.Spawn($"-{meleeResult.FeedbackDamage:F0}", new Vector2(screenX, screenY), lifetime: HitTextLifetime);
                else if (meleeResult.Kind == MeleeStrikeOutcomeKind.Severed)
                    _floatingTextMgr.Spawn("Severed!", new Vector2(screenX, screenY), lifetime: SeverKillTextLifetime);
                else if (meleeResult.Kind == MeleeStrikeOutcomeKind.Killed)
                    _floatingTextMgr.Spawn("Killed!", new Vector2(screenX, screenY), lifetime: SeverKillTextLifetime);
                break;
        }

        if (MathF.Abs(meleeResult.KnockbackDeltaX) > 0.0001f || MathF.Abs(meleeResult.KnockbackDeltaY) > 0.0001f)
            _applyPlayerKnockback(meleeResult.KnockbackDeltaX, meleeResult.KnockbackDeltaY);

        if (meleeResult.SeveredParts is { Count: > 0 } severed)
        {
            var dirX = meleeResult.FeedbackWorldX - attacker.X;
            var dirY = meleeResult.FeedbackWorldY - attacker.Y;
            NormaliseDirection(ref dirX, ref dirY);

            foreach (var limb in severed)
            {
                _severedLimbMgr.Spawn(
                    screenX, screenY,
                    limb.PartType, limb.Mass, limb.DamageDealt,
                    dirX, dirY,
                    meleeResult.FeedbackWorldX, meleeResult.FeedbackWorldY,
                    ctx.DepthLevel, ctx.DungeonIndex,
                    tileSize,
                    limb.SpeciesId,
                    limb.PrimaryMaterialId,
                    limb.BloodVolumeLitres,
                    limb.BloodColorPacked,
                    _getCreatureSpriteScale());
                _floatingTextMgr.Spawn($"{limb.PartType} severed!",
                    new Vector2(screenX, screenY - 20f), lifetime: SeverKillTextLifetime + 0.2f);
            }
        }

        if ((character.IsDead || character.Health <= 0f) && onDeathIntercepted?.Invoke() == true)
            return;
    }

    // ── Combat pipeline event ────────────────────────────────────────────

    /// <summary>
    /// Called when a combat resolution event fires. Updates the HUD if the player was the target.
    /// </summary>
    internal void OnCombatResolved(CombatHitOutcome outcome, CombatTarget target, CombatSource source)
    {
        var character = _characterService.GetCurrentCharacter();
        if (character is null)
            return;

        if (target.Target.Id == character.Id)
            _setLastPlayerCombatOutcome(outcome);
    }

    // ── Private helpers ──────────────────────────────────────────────────

    private static void NormaliseDirection(ref float dx, ref float dy)
    {
        var len = MathF.Sqrt(dx * dx + dy * dy);
        if (len > 0.01f) { dx /= len; dy /= len; }
        else { dx = 1f; dy = 0f; }
    }
}
