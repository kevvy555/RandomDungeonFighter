using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
using RandomDungeonFighter.CoreGameEngine.Input;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;
using RandomDungeonFighter.GraphicsEngine.Rendering;
using RandomDungeonFighter.GraphicsEngine.Services;
using System;
using Time = Nez.Time;

namespace RandomDungeonFighter.GraphicsEngine.Scenes;

/// <summary>
/// Handles all per-frame keyboard and mouse-wheel input for the dungeon scene.
/// Owns: debug toggles, render-state toggles, limb-inspector keys, inventory/menu keys,
/// camera zoom, Z-movement, and gameplay emotes/speed adjustments.
/// </summary>
internal sealed class DungeonInputController
{
    // ── Constants ────────────────────────────────────────────────────────────
    internal const float MinTileSize = 1.2f;
    internal const float MaxTileSize = 200f;
    internal const float ZoomStep = 4f;
    internal const float DebugCameraSpeed = 15f;

    internal static float ClampTileSizeAfterScroll(float currentTileSize, int scrollDelta) =>
        Math.Clamp(currentTileSize + MathF.Sign(scrollDelta) * ZoomStep, MinTileSize, MaxTileSize);

    // ── Dependencies ─────────────────────────────────────────────────────────
    private readonly IInputActionSource _input;
    private readonly DungeonHudController _hud;
    private readonly ComponentRenderState _renderState;
    private readonly GameSessionController _sessionController;
    private readonly DungeonRenderCoordinator _rendering;
    private readonly CharacterService _characterService;
    private readonly Action? _onOpenCrafting;
    private readonly Action? _onOpenSaveGame;
    private readonly MonsterService? _monsterService;
    private readonly Action _syncWorld;
    private readonly Action<bool> _cyclePlayerSwing;

    /// <summary>Set after OnStart once the limb renderer is available.</summary>
    internal CreatureLimbRenderer? PlayerLimbRenderer { get; set; }
    internal MiningSwingHandler? MiningHandler { get; set; }

    // ── Constructor ──────────────────────────────────────────────────────────
    internal DungeonInputController(
        IInputActionSource input,
        DungeonHudController hud,
        ComponentRenderState renderState,
        GameSessionController sessionController,
        DungeonRenderCoordinator rendering,
        CharacterService characterService,
        Action? onOpenCrafting,
        Action? onOpenSaveGame,
        MonsterService? monsterService,
        Action syncWorld,
        Action<bool> cyclePlayerSwing)
    {
        _input = input;
        _hud = hud;
        _renderState = renderState;
        _sessionController = sessionController;
        _rendering = rendering;
        _characterService = characterService;
        _onOpenCrafting = onOpenCrafting;
        _onOpenSaveGame = onOpenSaveGame;
        _monsterService = monsterService;
        _syncWorld = syncWorld;
        _cyclePlayerSwing = cyclePlayerSwing;
    }

    // ── Debug panel toggle + render-state toggles ────────────────────────────

    /// <summary>
    /// Handles all keyboard toggles: debug panel, render-state cycles, limb-inspector
    /// visibility, and render-layer overrides. Call once per frame before game logic.
    /// </summary>
    internal void ProcessKeyboardToggles()
    {
        // ── Debug panel (complex — must run first) ──
        if (_input.WasPressed(InputAction.ToggleDebugPanel))
        {
            _renderState.ShowDebugPanel = !_renderState.ShowDebugPanel;
            if (!_renderState.ShowDebugPanel)
                _hud.DebugViewLayer = -1;
            _hud.DebugWindowRoot?.SetVisible(_renderState.ShowDebugPanel);
            if (_hud.DebugStatusPanel is not null)
            {
                _hud.DebugStatusPanel.SetVisible(_renderState.ShowDebugPanel);
                if (_renderState.ShowDebugPanel)
                {
                    if (_hud.DebugStatusPanel.GetParent() is null)
                        _hud.StatusPanelTable?.Add(_hud.DebugStatusPanel).Left();
                }
                else
                {
                    _hud.DebugStatusPanel.Remove();
                }
            }
        }

        // ── Render / debug state cycles ──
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
        if (_input.WasPressed(InputAction.ToggleMiningRaycastDebug) && MiningHandler is not null)
            MiningHandler.SetRaycastDebugEnabled(!MiningHandler.ShowRaycastDebug);
        if (_input.WasPressed(InputAction.ToggleLimbInspectorPanel))
            _renderState.ShowLimbInspectorPanelUi = !_renderState.ShowLimbInspectorPanelUi;

        // Toggle head + torso visibility in the limb inspector shared hidden set
        if (_input.WasPressed(InputAction.ToggleHeadTorsoVisibility) && _hud.LimbInspectorPanel is not null)
        {
            var hidden = _hud.LimbInspectorPanel.HiddenTypes;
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

        // ── Per-layer render toggles (previously inline in Update) ──
        if (_input.WasPressed(InputAction.ToggleContours)) _renderState.ShowContours = !_renderState.ShowContours;
        if (_input.WasPressed(InputAction.ToggleContourMask)) _renderState.ShowContourMask = !_renderState.ShowContourMask;
        if (_input.WasPressed(InputAction.ToggleDistanceField)) _renderState.ShowDistanceField = !_renderState.ShowDistanceField;
        if (_input.WasPressed(InputAction.ToggleFloor)) _renderState.ShowFloor = !_renderState.ShowFloor;
        if (_input.WasPressed(InputAction.ToggleInteriorWalls)) _renderState.ShowInteriorWalls = !_renderState.ShowInteriorWalls;
        if (_input.WasPressed(InputAction.ToggleExteriorWalls)) _renderState.ShowExteriorWalls = !_renderState.ShowExteriorWalls;
    }

    // ── Limb inspector ───────────────────────────────────────────────────────

    /// <summary>
    /// Player limb inspector: arrows adjust pitch/rotation for the selected type; PageDown/RShift adjust roll;
    /// PageUp toggles visibility; Insert resets offsets for the selection; Backspace clears all offsets.
    /// Gated when inventory is open or when creatures are not drawn (invisible layer).
    /// </summary>
    internal void ProcessLimbInspectorKeys(bool popupOpen)
    {
        if (!popupOpen)
        {
            var currentCharacter = _characterService.GetCurrentCharacter();
            if (currentCharacter is not null)
            {
                const float weaponHoldTiltStepRadians = (float)(5.0 * Math.PI / 180.0);
                var participatingHandSideIndexes = PlayerLimbRenderer?.ParticipatingHandSideIndexes ?? [];

                if (_input.WasPressed(InputAction.RotateWeaponHoldRight))
                    currentCharacter.StepDominantParticipatingWeaponHoldTilt(participatingHandSideIndexes, weaponHoldTiltStepRadians);
                if (_input.WasPressed(InputAction.RotateWeaponHoldLeft))
                    currentCharacter.StepDominantParticipatingWeaponHoldTilt(participatingHandSideIndexes, -weaponHoldTiltStepRadians);
            }
        }

        if (popupOpen || !_renderState.ShowLimbInspectorPanel)
            return;

        var character = _characterService.GetCurrentCharacter();
        if (character is null || character.BodyParts.Count == 0)
            return;

        var parts = character.BodyParts;
        var panel = _hud.LimbInspectorPanel;
        var sel = panel?.SelectedPartType;

        if (_input.WasPressed(InputAction.LimbInspectorPitchUp))
            _hud.LimbInspectorRuntime.StepPitch(sel, parts, 1);
        if (_input.WasPressed(InputAction.LimbInspectorPitchDown))
            _hud.LimbInspectorRuntime.StepPitch(sel, parts, -1);
        if (_input.WasPressed(InputAction.LimbInspectorRotateRight))
            _hud.LimbInspectorRuntime.StepRotation(sel, parts, 1);
        if (_input.WasPressed(InputAction.LimbInspectorRotateLeft))
            _hud.LimbInspectorRuntime.StepRotation(sel, parts, -1);
        if (_input.WasPressed(InputAction.LimbInspectorRollRight))
            _hud.LimbInspectorRuntime.StepRoll(sel, parts, 1);
        if (_input.WasPressed(InputAction.LimbInspectorRollLeft))
            _hud.LimbInspectorRuntime.StepRoll(sel, parts, -1);

        if (_input.WasPressed(InputAction.LimbInspectorResetSelected))
            _hud.LimbInspectorRuntime.ResetSelected(sel);
        if (_input.WasPressed(InputAction.LimbInspectorResetAll))
            _hud.LimbInspectorRuntime.ResetAll();
    }

    // ── Inventory / menu navigation ──────────────────────────────────────────

    internal void ProcessInventoryAndMenuKeys()
    {
        if (_input.WasPressed(InputAction.ToggleInventory))
            _hud.InventoryPopup?.Toggle();

        var combatPanelBlocked = _hud.IsBlockingGameplayUiOpen;
        if (!combatPanelBlocked && _input.WasPressed(InputAction.ToggleCombatConditionPanel))
            _hud.ToggleCompactCombatPanel();

        if (_input.WasPressed(InputAction.ToggleWalkTuningPanel))
            _hud.ToggleWalkTuningPanel();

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

    // ── Camera zoom ──────────────────────────────────────────────────────────

    internal void ProcessCameraAndZoom(int scrollDelta, bool popupOpen, bool blockScrollZoomForGameView)
    {
        if (!popupOpen && scrollDelta != 0 && !blockScrollZoomForGameView)
            _rendering.TileSize = ClampTileSizeAfterScroll(_rendering.TileSize, scrollDelta);
    }

    // ── Z movement / stair transitions ───────────────────────────────────────

    /// <summary>
    /// Handles vertical movement input: space-Z, surface altitude, stair transitions, and
    /// debug camera controls. Calls <c>syncWorld</c> whenever the world reference changes.
    /// </summary>
    internal void ProcessMovementInput()
    {
        if (_hud.IsBlockingGameplayUiOpen)
            return;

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
                _hud.SurfaceInfoDungeonIndex = -1;
            }
            if (_input.WasPressed(InputAction.CycleEntryNext))
            {
                _sessionController.CycleSurfaceEntry(1);
                _syncWorld();
                _hud.SurfaceInfoDungeonIndex = -1;
            }
            if (_input.WasPressed(InputAction.CycleEntryPrev))
            {
                _sessionController.CycleSurfaceEntry(-1);
                _syncWorld();
                _hud.SurfaceInfoDungeonIndex = -1;
            }
        }
        else if (_sessionController.IsUndergroundMode)
        {
            var yPressed = _input.WasPressed(InputAction.DebugZUp);
            var gPressed = _input.WasPressed(InputAction.DebugZDown);
            var rPressed = _input.WasPressed(InputAction.DebugCamReset);
            if (yPressed) { _rendering.DebugZOffset++; _rendering.MarkDebugMapDirty(); }
            if (gPressed) { _rendering.DebugZOffset--; _rendering.MarkDebugMapDirty(); }
            if (_input.IsPressed(InputAction.DebugCamUp)) _rendering.AdjustDebugCameraY(-DebugCameraSpeed * Time.DeltaTime);
            if (_input.IsPressed(InputAction.DebugCamDown)) _rendering.AdjustDebugCameraY(DebugCameraSpeed * Time.DeltaTime);
            if (_input.IsPressed(InputAction.DebugCamLeft)) _rendering.AdjustDebugCameraX(-DebugCameraSpeed * Time.DeltaTime);
            if (_input.IsPressed(InputAction.DebugCamRight)) _rendering.AdjustDebugCameraX(DebugCameraSpeed * Time.DeltaTime);
            var rConsumedByDebug = false;
            if (rPressed && _rendering.HasDebugCameraOffset)
            {
                _rendering.ResetDebugCamera();
                rConsumedByDebug = true;
            }

            if (_input.WasPressed(InputAction.MoveZUp) && !rConsumedByDebug)
            {
                if (_sessionController.TryStairsZLevel(-1))
                    _syncWorld();
                else if (_sessionController.TrySurfaceExit())
                    _syncWorld();
            }
            if (_input.WasPressed(InputAction.MoveZDown))
            {
                if (_sessionController.TryStairsZLevel(1))
                    _syncWorld();
            }
        }
        else
        {
            if (_input.WasPressed(InputAction.MoveZUp))
            {
                if (_sessionController.TryChangeZLevel(-1))
                    _syncWorld();
            }
            if (_input.WasPressed(InputAction.MoveZDown))
            {
                if (_sessionController.TryChangeZLevel(1))
                    _syncWorld();
            }
        }
    }

    // ── Gameplay inputs: speed adjustments and emotes ────────────────────────

    /// <summary>
    /// Handles debug speed adjustments and animation emote inputs.
    /// Gated by <paramref name="popupOpen"/> for emotes.
    /// </summary>
    internal void ProcessGameplayInputs(bool popupOpen)
    {
        if (_input.WasPressed(InputAction.SpeedUp))
            _sessionController.SpeedTilesPerSecond = Math.Min(40f, _sessionController.SpeedTilesPerSecond + 2f);
        if (_input.WasPressed(InputAction.SpeedDown))
            _sessionController.SpeedTilesPerSecond = Math.Max(2f, _sessionController.SpeedTilesPerSecond - 2f);

        if (!popupOpen && _input.WasPressed(InputAction.DungeonHeadNod))
            PlayerLimbRenderer?.PlayDungeonHeadNod();
        if (!popupOpen && _input.WasPressed(InputAction.LegKickLeft))
            PlayerLimbRenderer?.PlayLeftLegKick();
        if (!popupOpen && _input.WasPressed(InputAction.LegKickRight))
            PlayerLimbRenderer?.PlayRightLegKick();

        if (_input.WasPressed(InputAction.CyclePlayerSwing))
            _cyclePlayerSwing(popupOpen);
    }
}
