using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Nez;
using RandomDungeonFighter.CoreGameEngine.Combat.Motion;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
using RandomDungeonFighter.CoreGameEngine.Input;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Sound;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.GraphicsEngine.Rendering;
using System;
using System.Collections.Generic;
using System.Linq;

namespace RandomDungeonFighter.GraphicsEngine.Scenes;

public sealed partial class DungeonGameScene
{
    // -----------------------------------------------------------------------
    //  Main update loop
    // -----------------------------------------------------------------------

    public override void Update()
    {
        base.Update();

        // ── Guard & Clock ──────────────────────────────────────────────────
        if (IsArenaMode && _arenaOverlayVisible)
            return;

        ArenaCheckFightEnd();
        _combatPipeline?.GameTimeService.Update(Time.DeltaTime);
        SyncWorld();

        // ── Input Capture ──────────────────────────────────────────────────
        var mouse = Mouse.GetState();
        _input.Update();

        var popupOpen = _hud.InventoryPopup?.IsVisible ?? false;
        _inputController.ProcessKeyboardToggles();
        _inputController.ProcessInventoryAndMenuKeys();
        _inputController.ProcessLimbInspectorKeys(popupOpen);

        var scrollDelta = mouse.ScrollWheelValue - _prevScrollValue;
        _inputController.ProcessCameraAndZoom(scrollDelta, popupOpen,
            blockScrollZoomForGameView: _hud.IsMouseOverCompactCombatPanel(new Vector2(mouse.X, mouse.Y)));

        // ── World Interaction ──────────────────────────────────────────────
        if (!popupOpen)
            UpdateHoverTile(mouse);
        else
            _rendering.HoverTile = null;

        _interaction.TickMiningCooldown();
        TickAttackRecovery();
        _interaction.ProcessMouseInteractions(mouse, _prevMouse, popupOpen);

        // ── Session Update ─────────────────────────────────────────────────
        var prevSegment = _world.Player.Position.Segment;
        _sessionController.StrideSpeedMultiplier = _playerLimbRenderer?.StrideSpeedMultiplier ?? 1f;

        UpdateCarryMassState(); // CRITICAL: must run before session update so encumbrance affects stamina drain
        var input = BuildInputState(popupOpen, blockMoveForAttackMotion: _attack.AttackRunner is not null);
        _sessionController.Update(input, Time.DeltaTime);

        // ── Animation & Audio ──────────────────────────────────────────────
        var isMoving = input.Up || input.Down || input.StrafeLeft || input.StrafeRight;
        _bodyRenderer?.Update(Time.DeltaTime, isMoving);
        _playerLimbRenderer?.Update(Time.DeltaTime, isMoving, _sessionController.EffectiveSpeedTilesPerSecond);
        DetectWeaponChangeAndRecalculateGrip();

        if (isMoving && _sessionController.IsSurfaceMode)
            _hud.SurfaceInfoDungeonIndex = -1;

        ProcessSoundUpdate(isMoving);

        // ── Post-Session World Sync & Combat ───────────────────────────────
        SyncWorld();
        _combatController.ProcessPlayerAttackMotion(Time.DeltaTime);
        _world.Player.Rotation = _sessionController.FacingAngle;
        HandleSegmentSwapCamera(prevSegment, _world.Player.Position.Segment);

        // ── Gameplay Inputs & Monsters ─────────────────────────────────────
        _inputController.ProcessGameplayInputs(popupOpen);
        _inputController.ProcessMovementInput();

        if (_sessionController.IsUndergroundMode && _monsterService is not null)
            _monsters.Update(Time.DeltaTime);

        _combatController.TickCombatServices();

        // ── UI & Effects ───────────────────────────────────────────────────
        TickUiAndEffects();

        // ── Frame State ────────────────────────────────────────────────────
        _prevScrollValue = mouse.ScrollWheelValue;
        _prevMouse = mouse;
    }

    // -----------------------------------------------------------------------
    //  Per-frame helpers
    // -----------------------------------------------------------------------

    private void SyncWorld() => _world = _sessionController.World;

    private void TickAttackRecovery()
    {
        _attack.SwingAnim.Tick(Time.DeltaTime);
        _combatController.FinishMiningSwingLimbAfterDigAnim(_attack.SwingAnim.IsActive);
        if (_attack.RecoveryRemaining > 0f)
        {
            _attack.RecoveryRemaining -= Time.DeltaTime;
            if (_attack.RecoveryRemaining < 0f)
                _attack.RecoveryRemaining = 0f;
        }
    }

    private InputState BuildInputState(bool popupOpen, bool blockMoveForAttackMotion)
    {
        if (popupOpen || blockMoveForAttackMotion)
            return InputState.None;

        return new InputState(
            Up: _input.IsPressed(InputAction.MoveUp),
            Down: _input.IsPressed(InputAction.MoveDown),
            Left: _input.IsPressed(InputAction.MoveLeft),
            Right: _input.IsPressed(InputAction.MoveRight),
            TurnLeft: _input.IsPressed(InputAction.TurnLeft),
            TurnRight: _input.IsPressed(InputAction.TurnRight),
            StrafeLeft: _input.IsPressed(InputAction.StrafeLeft),
            StrafeRight: _input.IsPressed(InputAction.StrafeRight),
            Run: _input.IsPressed(InputAction.Run),
            Jump: _input.IsPressed(InputAction.Jump));
    }

    private void HandleSegmentSwapCamera(SegmentAddress prevSegment, SegmentAddress newSegment)
    {
        if (prevSegment == newSegment || _sessionController.IsSurfaceMode || _sessionController.IsSpaceMode)
            return;

        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        _rendering.AdjustCameraX(-(float)(newSegment.SegX - prevSegment.SegX) * segSize * _rendering.TileSize);
        _rendering.AdjustCameraY(-(float)(newSegment.SegY - prevSegment.SegY) * segSize * _rendering.TileSize);
    }

    private void TickUiAndEffects()
    {
        _hud.UpdateHud();
        _floatingTextMgr.Update();

        var showLimbPanel = _renderState.ShowLimbInspectorPanel && _renderState.ShowLimbInspectorPanelUi;
        _hud.LimbInspectorPanel?.UpdateVisibility(showLimbPanel);
        _hud.LimbInspectorPanel?.RefreshPyrLabels(_hud.LimbInspectorRuntime);

        if (_tileRenderer is not null)
            _tileRenderer.HiddenPartTypes = _hud.LimbInspectorPanel?.HiddenTypes;
        if (_monsterRenderer is not null)
            _monsterRenderer.HiddenPartTypes = _hud.LimbInspectorPanel?.HiddenTypes;

        _severedLimbMgr.Update(Time.DeltaTime);
        _effects.TickLimbBloodDrain(Time.DeltaTime);

        if (_hud.CompletionOverlayTimer > 0f)
            _hud.CompletionOverlayTimer -= Time.DeltaTime;

        _combatController.UpdateDebugOverlay();
    }

    private void DetectWeaponChangeAndRecalculateGrip()
    {
        var currentWeaponId = _characterService.GetCurrentCharacter()?.MainHandItemId;
        if (currentWeaponId != _lastKnownWeaponId)
        {
            _lastKnownWeaponId = currentWeaponId;
            _combatController.RecalculatePlayerGrip();
        }
    }

    private void ProcessSoundUpdate(bool isMoving)
    {
        if (_soundService is null) return;

        _soundService.Update(Time.DeltaTime);

        var seg = _world.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        var listenX = (float)(seg.SegX * segSize + _world.Player.X);
        var listenY = (float)(seg.SegY * segSize + _world.Player.Y);
        _soundService.SetListenerPosition(listenX, listenY);

        if (isMoving && _sessionController.IsUndergroundMode)
        {
            _playerFootstepAccum += _sessionController.SpeedTilesPerSecond * Time.DeltaTime;
            if (_playerFootstepAccum >= FootstepDistanceThreshold)
            {
                _playerFootstepAccum -= FootstepDistanceThreshold;
                _soundService.Play(GameSoundId.PlayerFootstep);
            }
        }
        else
        {
            _playerFootstepAccum = 0f;
        }
    }

    // -----------------------------------------------------------------------
    //  Hover tile helper
    // -----------------------------------------------------------------------

    private void UpdateHoverTile(MouseState mouse)
    {
        var map = _world.Map;
        var worldX = (mouse.X + _rendering.CameraPx.X) / _rendering.TileSize;
        var worldY = (mouse.Y + _rendering.CameraPx.Y) / _rendering.TileSize;
        var x = (int)MathF.Floor(worldX);
        var y = (int)MathF.Floor(worldY);

        // Accept tiles within the current segment AND immediate neighbour segments
        // so the player can dig into adjacent segments without crossing first.
        var maxReach = map.Width + map.Width; // one extra segment in each direction
        if (x < -map.Width || y < -map.Height || x >= maxReach || y >= maxReach)
        {
            _rendering.HoverTile = null;
            return;
        }

        _rendering.HoverTile = (x, y);
    }

    // ── Carry mass state ────────────────────────────────────────────────────

    /// <summary>
    /// Computes and writes <see cref="CreatureEntity.MaxCarryMass"/> and
    /// <see cref="CreatureEntity.CurrentCarryMass"/> onto the current character.
    /// Called before <c>_sessionController.Update</c> so encumbrance correctly
    /// affects stamina drain during the same frame.
    /// </summary>
    private void UpdateCarryMassState()
    {
        var character = _characterService.GetCurrentCharacter();
        if (character is null) return;

        character.MaxCarryMass = character.Strength * 5.0;

        if (_derivedStatsService is null || _definitionStore is null)
            return;

        var totalMass = 0.0;
        var wielder = (ICreatureStats)character;
        var allItemIds = new List<EntityId>();
        if (character.MainHandItemId is { } heldId)
            allItemIds.Add(heldId);
        allItemIds.AddRange(character.OwnedItemIds);

        foreach (var itemId in allItemIds.Distinct())
        {
            var item = _characterService.GetItem(itemId);
            if (item is null) continue;
            var stats = _derivedStatsService.ComputeItem(item, wielder, _definitionStore);
            totalMass += stats.TotalMass;
        }

        foreach (var chunk in character.ResourceChunks.Values)
            totalMass += chunk.Mass;

        character.CurrentCarryMass = totalMass;
    }
}
