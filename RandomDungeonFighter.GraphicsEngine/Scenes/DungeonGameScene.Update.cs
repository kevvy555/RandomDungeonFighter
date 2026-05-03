using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Nez;
using RandomDungeonFighter.CoreGameEngine.Combat.Motion;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Input;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Sound;
using RandomDungeonFighter.GraphicsEngine.Rendering;
using System;
using System.Collections.Generic;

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
        _gameTimeService?.Update(Time.DeltaTime);

        // Track the current world reference (may change after segment swap)
        _world = _sessionController.World;

        var mouse = Mouse.GetState();
        var keyboard = Keyboard.GetState();

        _input.Update();

        if (_input.WasPressed(InputAction.ToggleDebugPanel))
        {
            _renderState.ShowDebugPanel = !_renderState.ShowDebugPanel;
            if (!_renderState.ShowDebugPanel)
                _debugViewLayer = -1;
            _debugWindowRoot?.SetVisible(_renderState.ShowDebugPanel);
            if (_debugStatusPanel is not null)
            {
                _debugStatusPanel.SetVisible(_renderState.ShowDebugPanel);
                // Collapse layout space when hidden so the status panel background
                // doesn't extend over the invisible debug rows.
                if (_renderState.ShowDebugPanel)
                {
                    if (_debugStatusPanel.GetParent() is null)
                        _statusPanelTable?.Add(_debugStatusPanel).Left();
                }
                else
                {
                    _debugStatusPanel.Remove();
                }
            }
        }

        ProcessKeyboardToggles();
        ProcessInventoryAndMenuKeys();

        // Block all game interaction (scrolling, hover, movement, digging) while popup is open
        var popupOpen = _inventoryPopup?.IsVisible ?? false;

        ProcessLimbInspectorKeys(popupOpen);

        var scrollDelta = mouse.ScrollWheelValue - _prevScrollValue;
        ProcessCameraAndZoom(keyboard, mouse, scrollDelta, popupOpen, blockScrollZoomForGameView: _compactCombatConditionPanel?.IsMouseOverCombatPanel(new Vector2(mouse.X, mouse.Y)) ?? false);
        TryCyclePlayerSwingType(scrollDelta, popupOpen);

        if (!popupOpen)
            UpdateHoverTile(mouse);
        else
            _hoverTile = null;

        // Hold-to-dig in underground mode, hold-to-dig on surface, click-to-attack otherwise
        if (_miningHandler is not null) _miningHandler.NoWeaponMessageCooldown -= Time.DeltaTime;

        // Update weapon swing animation
        _swingAnim.Tick(Time.DeltaTime);
        if (_playerMeleeRecoveryRemaining > 0f)
        {
            _playerMeleeRecoveryRemaining -= Time.DeltaTime;
            if (_playerMeleeRecoveryRemaining < 0f)
                _playerMeleeRecoveryRemaining = 0f;
        }
        var doorClickedThisFrame = false;
        if (!popupOpen && _sessionController.IsUndergroundMode)
        {
            // Door click interaction: single right-click on a door panel opens/closes it.
            // Uses sub-tile mouse world position for precise panel hit-testing.
            if (mouse.RightButton == ButtonState.Pressed && _prevMouse.RightButton == ButtonState.Released)
            {
                var clickedUiDoor = IsMouseOverHud();
                // Compute sub-tile world position from mouse screen position
                var doorWorldX = (mouse.X + _cameraPx.X) / _tileSize;
                var doorWorldY = (mouse.Y + _cameraPx.Y) / _tileSize;
                if (!clickedUiDoor && (_doorHandler?.TryClickDoor(doorWorldX, doorWorldY) ?? false))
                {
                    // Door was interacted with — skip dig/attack and pickup on this click
                    if (_miningHandler is not null) _miningHandler.DigCooldown = 0.25f;
                    doorClickedThisFrame = true;
                }
            }

            _miningHandler?.ProcessDigSwing(mouse, underground: true, _hoverTile);
        }
        else if (!popupOpen && _sessionController.IsSurfaceMode)
        {
            // Left-click on a surface dungeon entry tile shows the dungeon info panel
            if (mouse.LeftButton == ButtonState.Pressed && _prevMouse.LeftButton == ButtonState.Released
                && !IsMouseOverHud() && _hoverTile is { } surfTile)
            {
                var entryOverlay = _sessionController.SurfaceEntryOverlay;
                if (entryOverlay is not null
                    && surfTile.Y >= 0 && surfTile.Y < entryOverlay.GetLength(0)
                    && surfTile.X >= 0 && surfTile.X < entryOverlay.GetLength(1)
                    && entryOverlay[surfTile.Y, surfTile.X])
                {
                    _surfaceInfoDungeonIndex = _sessionController.ResolveSurfaceEntryDungeonIndex(surfTile.X, surfTile.Y);
                }
                else
                {
                    _surfaceInfoDungeonIndex = -1;
                }
            }

            _miningHandler?.ProcessDigSwing(mouse, underground: false, _hoverTile);
        }
        else if (!popupOpen && mouse.LeftButton == ButtonState.Pressed && _prevMouse.LeftButton == ButtonState.Released)
        {
            if (!IsMouseOverHud())
                ProcessFreeRoamPlayerMelee();
        }

        if (IsArenaMode
            && _arenaParticleProbeEnabled
            && !popupOpen
            && mouse.LeftButton == ButtonState.Pressed
            && _prevMouse.LeftButton == ButtonState.Released
            && !IsMouseOverHud())
        {
            SpawnArenaParticleProbe(mouse.X, mouse.Y);
        }

        // Right-click: pick up dropped parts, weapons, limbs, or loot keys from corpses
        // Skip if a door was already interacted with on this frame
        if (!popupOpen && !doorClickedThisFrame && mouse.RightButton == ButtonState.Pressed && _prevMouse.RightButton == ButtonState.Released
            && (_droppedParts.Count > 0 || _droppedLimbs.Count > 0 || (_monsterService is not null
                && (_monsterService.DroppedItems.Count > 0 || _monsterService.DeadMonsters.Count > 0))
                || (_sessionController.CurrentDigState?.ResourceChunks.Count > 0)
                || (_sessionController.CurrentDigState?.PlacedObjects.Count > 0)))
        {
            if (!IsMouseOverHud())
            {
                // Convert screen mouse position to world tile coordinates
                var worldX = (mouse.X + _cameraPx.X) / _tileSize;
                var worldY = (mouse.Y + _cameraPx.Y) / _tileSize;
                var clickPos = new Vector2(worldX, worldY);
                if (!(_pickupHandler?.TryLootCorpse(clickPos) ?? false))
                    if (!(_pickupHandler?.TryPickupDroppedPart(clickPos) ?? false))
                        if (!(_pickupHandler?.TryPickupDroppedLimb(clickPos) ?? false))
                            if (!(_pickupHandler?.TryPickupDroppedWeapon(clickPos) ?? false))
                                if (!(_pickupHandler?.TryPickupFloorChunk(clickPos) ?? false))
                                    _pickupHandler?.TryPickupPlacedObject(clickPos);
            }
        }

        var blockMoveForAttackMotion = _playerAttackRunner is not null;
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
        _sessionController.Update(input, Time.DeltaTime);

        // Update character body walk animation
        var isMoving = input.Up || input.Down || input.StrafeLeft || input.StrafeRight;
        _bodyRenderer?.Update(Time.DeltaTime, isMoving);
        _playerLimbRenderer?.Update(Time.DeltaTime, isMoving, _sessionController.EffectiveSpeedTilesPerSecond);

        // Detect weapon changes (equip/unequip/pickup/break) and recalculate grip
        {
            var currentWeaponId = _characterService.GetCurrentCharacter()?.MainHandItemId;
            if (currentWeaponId != _lastKnownWeaponId)
            {
                _lastKnownWeaponId = currentWeaponId;
                RecalculatePlayerGrip();
            }
        }

        // Dismiss surface dungeon info panel when the player starts moving
        if (isMoving && _sessionController.IsSurfaceMode)
            _surfaceInfoDungeonIndex = -1;

        // Sound system per-frame update
        ProcessSoundUpdate(isMoving);

        // Re-sync world reference after potential segment swap
        _world = _sessionController.World;
        ProcessPlayerAttackMotion(Time.DeltaTime);
        _world.Player.Rotation = _sessionController.FacingAngle;
        var newSegment = _world.Player.Position.Segment;

        // When a segment swap wraps the player coordinates, offset the camera by the
        // same amount so the view stays visually continuous instead of jumping.
        // In surface mode the player never moves from centre, so no offset is needed.
        if (prevSegment != newSegment && !_sessionController.IsSurfaceMode && !_sessionController.IsSpaceMode)
        {
            var segSize = _sessionController.Session.Config.SegmentSizeTiles;
            _cameraPx.X -= (float)(newSegment.SegX - prevSegment.SegX) * segSize * _tileSize;
            _cameraPx.Y -= (float)(newSegment.SegY - prevSegment.SegY) * segSize * _tileSize;
        }

        if (_input.WasPressed(InputAction.SpeedUp)) _sessionController.SpeedTilesPerSecond = Math.Min(40f, _sessionController.SpeedTilesPerSecond + 2f);
        if (_input.WasPressed(InputAction.SpeedDown)) _sessionController.SpeedTilesPerSecond = Math.Max(2f, _sessionController.SpeedTilesPerSecond - 2f);
        if (!popupOpen && _input.WasPressed(InputAction.DungeonHeadNod))
            _playerLimbRenderer?.PlayDungeonHeadNod();
        if (!popupOpen && _input.WasPressed(InputAction.LegKickLeft))
            _playerLimbRenderer?.PlayLeftLegKick();
        if (!popupOpen && _input.WasPressed(InputAction.LegKickRight))
            _playerLimbRenderer?.PlayRightLegKick();
        if (_input.WasPressed(InputAction.ToggleContours)) _renderState.ShowContours = !_renderState.ShowContours;
        if (_input.WasPressed(InputAction.ToggleContourMask)) _renderState.ShowContourMask = !_renderState.ShowContourMask;
        if (_input.WasPressed(InputAction.ToggleDistanceField)) _renderState.ShowDistanceField = !_renderState.ShowDistanceField;
        if (_input.WasPressed(InputAction.ToggleFloor)) _renderState.ShowFloor = !_renderState.ShowFloor;
        if (_input.WasPressed(InputAction.ToggleInteriorWalls)) _renderState.ShowInteriorWalls = !_renderState.ShowInteriorWalls;
        if (_input.WasPressed(InputAction.ToggleExteriorWalls)) _renderState.ShowExteriorWalls = !_renderState.ShowExteriorWalls;

        ProcessMovementInput(keyboard);

        // Regenerate stamina between swings (paused during swing cooldown)
        ProcessStaminaRegen();

        // Update monster system (underground or arena)
        if ((_sessionController.IsUndergroundMode || IsArenaMode) && _monsterService is not null)
        {
            UpdateMonsters(Time.DeltaTime);
        }

        // Tick death timers on all living monsters (vital organ failure countdowns)
        if (_deathTimerService is not null && _monsterService is not null && _gameTimeService is not null)
        {
            var deltaGameSec = _gameTimeService.DeltaGameTime;
            var playerCharacter = _characterService.GetCurrentCharacter();
            if (playerCharacter is not null && playerCharacter.DeathState is not null && !playerCharacter.DeathState.IsDead)
                _deathTimerService.Tick(playerCharacter, deltaGameSec);

            foreach (var m in _monsterService.Monsters)
            {
                if (m.DeathState is not null && !m.DeathState.IsDead)
                    _deathTimerService.Tick(m, deltaGameSec);
            }
        }

        // Advance corpse decay stages on dead creatures
        _corpseDec?.Update(_monsterService?.DeadMonsters ?? (IEnumerable<CreatureEntity>)Array.Empty<CreatureEntity>());

        // Run scrap cleanup once per game-day
        if (_scrapCleanupService is not null && _gameTimeService is not null
            && _sessionController.CurrentDigState is { } scrapDigState)
        {
            var currentGameDay = (long)(_gameTimeService.TotalGameSeconds / 86400.0);
            if (currentGameDay > _lastScrapCleanupGameDay)
            {
                _lastScrapCleanupGameDay = currentGameDay;
                _scrapCleanupService.Cleanup(scrapDigState.PlacedObjects);
            }
        }

        UpdateHudLabels();
        UpdateFloatingTexts();
        var showLimbPanel = _renderState.ShowLimbInspectorPanel && _renderState.ShowLimbInspectorPanelUi;
        _limbInspectorPanel?.UpdateVisibility(showLimbPanel);
        _limbInspectorPanel?.RefreshPyrLabels(_limbInspectorRuntime);
        if (_tileRenderer is not null)
            _tileRenderer.HiddenPartTypes = _limbInspectorPanel?.HiddenTypes;
        if (_monsterRenderer is not null)
            _monsterRenderer.HiddenPartTypes = _limbInspectorPanel?.HiddenTypes;
        _severedLimbMgr.Update(Time.DeltaTime);
        TickLimbBloodDrain(Time.DeltaTime);

        if (_completionOverlayTimer > 0f)
            _completionOverlayTimer -= Time.DeltaTime;

        UpdateMeleeHitboxDebugOverlayForFrame();

        _prevScrollValue = mouse.ScrollWheelValue;
        _prevMouse = mouse;
    }

    // -----------------------------------------------------------------------
    //  Keyboard / input processing helpers
    // -----------------------------------------------------------------------

    private void ProcessKeyboardToggles()
    {
        if (_input.WasPressed(InputAction.MasterDebugToggle))
            _renderState.ApplyMasterToggle();
        if (_input.WasPressed(InputAction.CycleEnvironment))
            _renderState.Environment = ComponentRenderState.Cycle(_renderState.Environment);
        if (_input.WasPressed(InputAction.CycleCreatures))
            _renderState.Creatures = ComponentRenderState.Cycle(_renderState.Creatures);
        if (_input.WasPressed(InputAction.CycleBlood))
            _renderState.Blood = ComponentRenderState.Cycle(_renderState.Blood);
        if (_input.WasPressed(InputAction.CycleCorpses))
            _renderState.Corpses = ComponentRenderState.Cycle(_renderState.Corpses);
        if (_input.WasPressed(InputAction.CycleCollision))
            _renderState.Collision = ComponentRenderState.Cycle(_renderState.Collision);
        if (_input.WasPressed(InputAction.CycleLos))
            _renderState.Los = ComponentRenderState.Cycle(_renderState.Los);
        if (_input.WasPressed(InputAction.CycleCombatDebug))
            _renderState.CombatDebug = ComponentRenderState.Cycle(_renderState.CombatDebug);
        if (_input.WasPressed(InputAction.ToggleTileCoords))
            _renderState.ShowTileCoords = !_renderState.ShowTileCoords;
        if (_input.WasPressed(InputAction.ToggleCollisionDiagnostics))
            _renderState.ShowCollisionDiagnostics = !_renderState.ShowCollisionDiagnostics;
        if (IsArenaMode && _input.WasPressed(InputAction.ToggleArenaParticleProbe))
            _arenaParticleProbeEnabled = !_arenaParticleProbeEnabled;
        if (_input.WasPressed(InputAction.ToggleLimbInspectorPanel))
            _renderState.ShowLimbInspectorPanelUi = !_renderState.ShowLimbInspectorPanelUi;

        // Debug limb inspection: toggle head + torso visibility (same hidden set as limb inspector panel)
        if (_input.WasPressed(InputAction.ToggleHeadTorsoVisibility) && _limbInspectorPanel is not null)
        {
            var hidden = _limbInspectorPanel.HiddenTypes;
            if (hidden.Contains(BodyPartType.Head))
            {
                hidden.Remove(BodyPartType.Head);
                hidden.Remove(BodyPartType.Torso);
            }
            else
            {
                hidden.Add(BodyPartType.Head);
                hidden.Add(BodyPartType.Torso);
            }
        }
    }

    /// <summary>
    /// Player limb inspector: arrows adjust pitch/rotation for the selected type; PageDown/RShift adjust roll;
    /// PageUp toggles visibility; Insert resets offsets for the selection; Backspace clears all offsets.
    /// Gated when inventory is open or when creatures are not drawn (invisible layer).
    /// </summary>
    private void ProcessLimbInspectorKeys(bool popupOpen)
    {
        if (popupOpen || !_renderState.ShowLimbInspectorPanel)
            return;

        var character = _characterService.GetCurrentCharacter();
        if (character is null || character.BodyParts.Count == 0)
            return;

        var parts = character.BodyParts;
        var panel = _limbInspectorPanel;
        var sel = panel?.SelectedPartType;

        if (_input.WasPressed(InputAction.LimbInspectorPitchUp))
            _limbInspectorRuntime.StepPitch(sel, parts, 1);
        if (_input.WasPressed(InputAction.LimbInspectorPitchDown))
            _limbInspectorRuntime.StepPitch(sel, parts, -1);
        if (_input.WasPressed(InputAction.LimbInspectorRotateRight))
            _limbInspectorRuntime.StepRotation(sel, parts, 1);
        if (_input.WasPressed(InputAction.LimbInspectorRotateLeft))
            _limbInspectorRuntime.StepRotation(sel, parts, -1);
        if (_input.WasPressed(InputAction.LimbInspectorRollRight))
            _limbInspectorRuntime.StepRoll(sel, parts, 1);
        if (_input.WasPressed(InputAction.LimbInspectorRollLeft))
            _limbInspectorRuntime.StepRoll(sel, parts, -1);

        if (_input.WasPressed(InputAction.LimbInspectorResetSelected))
            _limbInspectorRuntime.ResetSelected(sel);

        if (_input.WasPressed(InputAction.LimbInspectorResetAll))
            _limbInspectorRuntime.ResetAll();
    }

    private void ProcessInventoryAndMenuKeys()
    {
        if (_input.WasPressed(InputAction.ToggleInventory))
            _inventoryPopup?.Toggle();

        var combatPanelBlocked = _inventoryPopup?.IsVisible ?? false;
        if (!combatPanelBlocked && _input.WasPressed(InputAction.ToggleCombatConditionPanel))
        {
            var next = !(_compactCombatConditionPanel?.IsHudVisible ?? false);
            _compactCombatConditionPanel?.SetHudVisible(next);
        }

        if (_input.WasPressed(InputAction.OpenCrafting))
        {
            var digState = _sessionController.CurrentDigState;
            if (_monsterService is not null && digState is not null)
                _monsterService.PersistToDigState(digState);
            _sessionController.SaveSnapshot();
            _onOpenCrafting?.Invoke();
        }

        if (_input.WasPressed(InputAction.OpenMenu))
        {
            var digState = _sessionController.CurrentDigState;
            if (_monsterService is not null && digState is not null)
                _monsterService.PersistToDigState(digState);
            _sessionController.SaveSnapshot();
            _onOpenSaveGame?.Invoke();
        }
    }

    private void ProcessCameraAndZoom(KeyboardState keyboard, MouseState mouse, int scrollDelta, bool popupOpen, bool blockScrollZoomForGameView)
    {
        if (!popupOpen && scrollDelta != 0 && !blockScrollZoomForGameView)
            _tileSize = Math.Clamp(_tileSize + (MathF.Sign(scrollDelta) * ZoomStep), MinTileSize, MaxTileSize);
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

    private void ProcessMovementInput(KeyboardState keyboard)
    {
        if (_sessionController.IsSpaceMode)
        {
            if (_input.IsPressed(InputAction.MoveZUp))
                _sessionController.AdjustSpaceZ(_sessionController.SpeedTilesPerSecond * Time.DeltaTime);
            if (_input.IsPressed(InputAction.MoveZDown))
                _sessionController.AdjustSpaceZ(-_sessionController.SpeedTilesPerSecond * Time.DeltaTime);
        }
        else if (_sessionController.IsSurfaceMode)
        {
            if (_input.IsPressed(InputAction.MoveZUp))
                _sessionController.AdjustAltitude(_sessionController.SpeedTilesPerSecond * Time.DeltaTime);
            if (_input.WasPressed(InputAction.MoveZDown))
            {
                _sessionController.EnterUnderground();
                _surfaceInfoDungeonIndex = -1;
            }
            if (_input.WasPressed(InputAction.CycleEntryNext))
            {
                _sessionController.CycleSurfaceEntry(1);
                _world = _sessionController.World;
                _surfaceInfoDungeonIndex = -1;
            }
            if (_input.WasPressed(InputAction.CycleEntryPrev))
            {
                _sessionController.CycleSurfaceEntry(-1);
                _world = _sessionController.World;
                _surfaceInfoDungeonIndex = -1;
            }
        }
        else if (_sessionController.IsUndergroundMode)
        {
            var yPressed = _input.WasPressed(InputAction.DebugZUp);
            var gPressed = _input.WasPressed(InputAction.DebugZDown);
            var rPressed = _input.WasPressed(InputAction.DebugCamReset);
            if (yPressed) { _debugZOffset++; _debugMapDirty = true; }
            if (gPressed) { _debugZOffset--; _debugMapDirty = true; }
            if (_input.IsPressed(InputAction.DebugCamUp)) _debugCameraOffsetTiles.Y -= DebugCameraSpeed * Time.DeltaTime;
            if (_input.IsPressed(InputAction.DebugCamDown)) _debugCameraOffsetTiles.Y += DebugCameraSpeed * Time.DeltaTime;
            if (_input.IsPressed(InputAction.DebugCamLeft)) _debugCameraOffsetTiles.X -= DebugCameraSpeed * Time.DeltaTime;
            if (_input.IsPressed(InputAction.DebugCamRight)) _debugCameraOffsetTiles.X += DebugCameraSpeed * Time.DeltaTime;
            var rConsumedByDebug = false;
            if (rPressed && (_debugZOffset != 0 || _debugCameraOffsetTiles != Vector2.Zero))
            {
                _debugZOffset = 0;
                _debugCameraOffsetTiles = Vector2.Zero;
                _debugMap = null;
                _debugMapDirty = false;
                rConsumedByDebug = true;
            }

            if (_input.WasPressed(InputAction.MoveZUp) && !rConsumedByDebug)
            {
                if (_sessionController.TryStairsZLevel(-1))
                    _world = _sessionController.World;
                else if (_sessionController.TrySurfaceExit())
                    _world = _sessionController.World;
            }
            if (_input.WasPressed(InputAction.MoveZDown))
            {
                if (_sessionController.TryStairsZLevel(1))
                    _world = _sessionController.World;
            }
        }
        else
        {
            if (_input.WasPressed(InputAction.MoveZUp))
            {
                if (_sessionController.TryChangeZLevel(-1))
                    _world = _sessionController.World;
            }
            if (_input.WasPressed(InputAction.MoveZDown))
            {
                if (_sessionController.TryChangeZLevel(1))
                    _world = _sessionController.World;
            }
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

    private void TryCyclePlayerSwingType(int scrollDelta, bool popupOpen)
    {
        if (popupOpen || scrollDelta == 0 || IsMouseOverHud())
            return;
        if (_sessionController.IsUndergroundMode || _sessionController.IsSurfaceMode)
            return;

        _playerSelectedAttackId = scrollDelta > 0
            ? CycleAttackIdForward(_playerSelectedAttackId)
            : CycleAttackIdBackward(_playerSelectedAttackId);
    }

    /// <summary>Forward -> Side -> Whirl -> Forward.</summary>
    private static AttackId CycleAttackIdForward(AttackId current) =>
        current switch
        {
            AttackId.Forward => AttackId.Side,
            AttackId.Side => AttackId.Whirl,
            _ => AttackId.Forward
        };

    /// <summary>Reverse of <see cref="CycleAttackIdForward"/>.</summary>
    private static AttackId CycleAttackIdBackward(AttackId current) =>
        current switch
        {
            AttackId.Forward => AttackId.Whirl,
            AttackId.Side => AttackId.Forward,
            _ => AttackId.Side
        };

    private void UpdateHoverTile(MouseState mouse)
    {
        var map = _world.Map;
        var worldX = (mouse.X + _cameraPx.X) / _tileSize;
        var worldY = (mouse.Y + _cameraPx.Y) / _tileSize;
        var x = (int)MathF.Floor(worldX);
        var y = (int)MathF.Floor(worldY);

        // Accept tiles within the current segment AND immediate neighbour segments
        // so the player can dig into adjacent segments without crossing first.
        var maxReach = map.Width + map.Width; // one extra segment in each direction
        if (x < -map.Width || y < -map.Height || x >= maxReach || y >= maxReach)
        {
            _hoverTile = null;
            return;
        }

        _hoverTile = (x, y);
    }
}
