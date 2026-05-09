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

        // Arena fight-end check (before any game logic)
        if (IsArenaMode && _arenaOverlayVisible)
            return; // Freeze gameplay when overlay is shown

        ArenaCheckFightEnd();

        // Advance game clock before any game logic
        _combatPipeline?.GameTimeService.Update(Time.DeltaTime);

        // Track the current world reference (may change after segment swap)
        _world = _sessionController.World;

        var mouse = Mouse.GetState();

        _input.Update();

        _inputController.ProcessKeyboardToggles();
        _inputController.ProcessInventoryAndMenuKeys();

        // Block all game interaction (scrolling, hover, movement, digging) while popup is open
        var popupOpen = _hud.InventoryPopup?.IsVisible ?? false;

        _inputController.ProcessLimbInspectorKeys(popupOpen);

        var scrollDelta = mouse.ScrollWheelValue - _prevScrollValue;
        _inputController.ProcessCameraAndZoom(scrollDelta, popupOpen, blockScrollZoomForGameView: _hud.IsMouseOverCompactCombatPanel(new Vector2(mouse.X, mouse.Y)));

        if (!popupOpen)
            UpdateHoverTile(mouse);
        else
            _rendering.HoverTile = null;

        // Hold-to-dig in underground mode, hold-to-dig on surface, click-to-attack otherwise
        _interaction.TickMiningCooldown();

        // Update weapon swing animation
        _attack.SwingAnim.Tick(Time.DeltaTime);
        if (_attack.RecoveryRemaining > 0f)
        {
            _attack.RecoveryRemaining -= Time.DeltaTime;
            if (_attack.RecoveryRemaining < 0f)
                _attack.RecoveryRemaining = 0f;
        }
        var doorClickedThisFrame = _interaction.ProcessMouseInteractions(mouse, _prevMouse, popupOpen);

        var blockMoveForAttackMotion = _attack.AttackRunner is not null;
        var input = popupOpen || blockMoveForAttackMotion
            ? InputState.None
            : new InputState(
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

        var prevSegment = _world.Player.Position.Segment;

        _sessionController.StrideSpeedMultiplier =
            _playerLimbRenderer?.StrideSpeedMultiplier ?? 1f;

        // Compute carry mass BEFORE session update so encumbrance affects stamina drain correctly.
        UpdateCarryMassState();

        _sessionController.Update(input, Time.DeltaTime);

        // Update character body walk animation
        var isMoving = input.Up || input.Down || input.StrafeLeft || input.StrafeRight;
        _bodyRenderer?.Update(Time.DeltaTime, isMoving);
        _playerLimbRenderer?.Update(Time.DeltaTime, isMoving, _sessionController.EffectiveSpeedTilesPerSecond);

        // Detect weapon changes (equip/unequip/pickup/break) and recalculate grip
        DetectWeaponChangeAndRecalculateGrip();

        // Dismiss surface dungeon info panel when the player starts moving
        if (isMoving && _sessionController.IsSurfaceMode)
            _hud.SurfaceInfoDungeonIndex = -1;

        // Sound system per-frame update
        ProcessSoundUpdate(isMoving);

        // Re-sync world reference after potential segment swap
        _world = _sessionController.World;
        _combatController.ProcessPlayerAttackMotion(Time.DeltaTime);
        _world.Player.Rotation = _sessionController.FacingAngle;
        var newSegment = _world.Player.Position.Segment;

        // When a segment swap wraps the player coordinates, offset the camera by the
        // same amount so the view stays visually continuous instead of jumping.
        // In surface mode the player never moves from centre, so no offset is needed.
        if (prevSegment != newSegment && !_sessionController.IsSurfaceMode && !_sessionController.IsSpaceMode)
        {
            var segSize = _sessionController.Session.Config.SegmentSizeTiles;
            _rendering.AdjustCameraX(-(float)(newSegment.SegX - prevSegment.SegX) * segSize * _rendering.TileSize);
            _rendering.AdjustCameraY(-(float)(newSegment.SegY - prevSegment.SegY) * segSize * _rendering.TileSize);
        }

        _inputController.ProcessGameplayInputs(popupOpen);
        _inputController.ProcessMovementInput();

        // Regenerate stamina between swings (paused during swing cooldown)
        ProcessStaminaRegen();

        // Update monster system in the shared underground flow
        if (_sessionController.IsUndergroundMode && _monsterService is not null)
        {
            _monsters.Update(Time.DeltaTime);
        }

        // Tick death timers, corpse decay, and scrap cleanup
        _combatController.TickCombatServices();

        _hud.UpdateHud();
        UpdateFloatingTexts();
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

        _prevScrollValue = mouse.ScrollWheelValue;
        _prevMouse = mouse;
    }

    // -----------------------------------------------------------------------
    //  Per-frame helpers
    // -----------------------------------------------------------------------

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

    private void ProcessStaminaRegen()
    {
        var regenCharacter = _characterService.GetCurrentCharacter();
        if (regenCharacter is null || (_miningHandler?.DigCooldown ?? 0f) > 0f) return;

        var regen = Math.Max(0.0, regenCharacter.StaminaRegenPerSecond) * Time.DeltaTime;
        regenCharacter.StaminaCurrent = Math.Min(regenCharacter.StaminaMax, regenCharacter.StaminaCurrent + regen);
        regenCharacter.RegenerateLifeforceFromEssence(Time.DeltaTime);
    }

    // -----------------------------------------------------------------------
    //  Hover tile and swing cycle helpers
    // -----------------------------------------------------------------------

    private void UpdateFloatingTexts() => _floatingTextMgr.Update();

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
