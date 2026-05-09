using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Nez;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
using RandomDungeonFighter.GraphicsEngine.Rendering;
using System;

namespace RandomDungeonFighter.GraphicsEngine.Scenes;

/// <summary>
/// Owns world-click routing for <see cref="DungeonGameScene"/>.
/// Handles door clicks, mining swings, surface dungeon entry selection, free-roam player melee,
/// arena particle probe, and pickup right-clicks. Reduces <c>Update()</c> to a single delegating call.
/// </summary>
internal sealed class DungeonInteractionController
{
    // ── Constants ───────────────────────────────────────────────────────────

    /// <summary>
    /// Dig cooldown (seconds) applied after a door interaction to prevent
    /// the player accidentally swinging through the door on the same click.
    /// </summary>
    internal const float DoorClickDigCooldown = 0.25f;

    // ── Handler references (owned by scene, shared here) ───────────────────

    /// <summary>Set by Bootstrap after content load.</summary>
    internal MiningSwingHandler? MiningHandler { get; set; }

    /// <summary>Set by Bootstrap after content load.</summary>
    internal DoorInteractionHandler? DoorHandler { get; set; }

    /// <summary>Set by Bootstrap after content load.</summary>
    internal ItemPickupHandler? PickupHandler { get; set; }

    // ── Injected dependencies ───────────────────────────────────────────────

    private readonly GameSessionController _sessionController;
    private readonly Func<bool> _isMouseOverHud;
    private readonly Func<Vector2> _getCameraPx;
    private readonly Func<float> _getTileSize;
    private readonly Func<(int X, int Y)?> _getHoverTile;
    private readonly Action<int> _setSurfaceInfoDungeonIndex;
    private readonly Action _processFreeRoamPlayerMelee;
    private readonly Func<bool> _isMiningSwingSelected;
    private readonly Action<MouseState, bool, (int X, int Y)?> _processDungeonCombatHold;
    private readonly Func<bool> _getIsArenaMode;
    private readonly Func<bool> _getArenaParticleProbeEnabled;
    private readonly Action<int, int> _spawnArenaParticleProbe;
    private readonly Func<bool> _hasPickupTargets;

    internal DungeonInteractionController(
        GameSessionController sessionController,
        Func<bool> isMouseOverHud,
        Func<Vector2> getCameraPx,
        Func<float> getTileSize,
        Func<(int X, int Y)?> getHoverTile,
        Action<int> setSurfaceInfoDungeonIndex,
        Action processFreeRoamPlayerMelee,
        Func<bool> isMiningSwingSelected,
        Action<MouseState, bool, (int X, int Y)?> processDungeonCombatHold,
        Func<bool> getIsArenaMode,
        Func<bool> getArenaParticleProbeEnabled,
        Action<int, int> spawnArenaParticleProbe,
        Func<bool> hasPickupTargets)
    {
        _sessionController = sessionController;
        _isMouseOverHud = isMouseOverHud;
        _getCameraPx = getCameraPx;
        _getTileSize = getTileSize;
        _getHoverTile = getHoverTile;
        _setSurfaceInfoDungeonIndex = setSurfaceInfoDungeonIndex;
        _processFreeRoamPlayerMelee = processFreeRoamPlayerMelee;
        _isMiningSwingSelected = isMiningSwingSelected;
        _processDungeonCombatHold = processDungeonCombatHold;
        _getIsArenaMode = getIsArenaMode;
        _getArenaParticleProbeEnabled = getArenaParticleProbeEnabled;
        _spawnArenaParticleProbe = spawnArenaParticleProbe;
        _hasPickupTargets = hasPickupTargets;
    }

    // ── Per-frame API ───────────────────────────────────────────────────────

    /// <summary>
    /// Decrements mining weapon message cooldown. Call every frame regardless of popup state,
    /// before <see cref="ProcessMouseInteractions"/>.
    /// </summary>
    internal void TickMiningCooldown()
    {
        if (MiningHandler is not null)
            MiningHandler.NoWeaponMessageCooldown -= Time.DeltaTime;
    }

    /// <summary>
    /// Routes all mouse world-interaction for the current frame:
    /// door clicks, mining swings, surface entry selection, free-roam melee, arena probe, and pickups.
    /// </summary>
    /// <returns><c>true</c> if a door was interacted with this frame, preventing pickup on the same click.</returns>
    internal bool ProcessMouseInteractions(MouseState mouse, MouseState prevMouse, bool popupOpen)
    {
        var cameraPx = _getCameraPx();
        var tileSize = _getTileSize();
        var hoverTile = _getHoverTile();

        var doorClickedThisFrame = false;

        if (!popupOpen && _sessionController.IsUndergroundMode)
        {
            // Door click: single right-click on a door panel opens/closes it.
            if (mouse.RightButton == ButtonState.Pressed && prevMouse.RightButton == ButtonState.Released)
            {
                var doorWorldX = (mouse.X + cameraPx.X) / tileSize;
                var doorWorldY = (mouse.Y + cameraPx.Y) / tileSize;
                if (!_isMouseOverHud() && (DoorHandler?.TryClickDoor(doorWorldX, doorWorldY) ?? false))
                {
                    if (MiningHandler is not null) MiningHandler.DigCooldown = DoorClickDigCooldown;
                    doorClickedThisFrame = true;
                }
            }

            if (_isMiningSwingSelected())
                MiningHandler?.ProcessDigSwing(mouse, underground: true, hoverTile);
            else
                _processDungeonCombatHold(mouse, true, hoverTile);
        }
        else if (!popupOpen && _sessionController.IsSurfaceMode)
        {
            // Left-click on a surface dungeon entry tile shows the info panel.
            if (mouse.LeftButton == ButtonState.Pressed && prevMouse.LeftButton == ButtonState.Released
                && !_isMouseOverHud() && hoverTile is { } surfTile)
            {
                var entryOverlay = _sessionController.SurfaceEntryOverlay;
                if (entryOverlay is not null
                    && surfTile.Y >= 0 && surfTile.Y < entryOverlay.GetLength(0)
                    && surfTile.X >= 0 && surfTile.X < entryOverlay.GetLength(1)
                    && entryOverlay[surfTile.Y, surfTile.X])
                {
                    _setSurfaceInfoDungeonIndex(_sessionController.ResolveSurfaceEntryDungeonIndex(surfTile.X, surfTile.Y));
                }
                else
                {
                    _setSurfaceInfoDungeonIndex(-1);
                }
            }

            if (_isMiningSwingSelected())
                MiningHandler?.ProcessDigSwing(mouse, underground: false, hoverTile);
            else
                _processDungeonCombatHold(mouse, false, hoverTile);
        }
        else if (!popupOpen
                 && mouse.LeftButton == ButtonState.Pressed
                 && prevMouse.LeftButton == ButtonState.Released
                 && !_isMouseOverHud())
        {
            _processFreeRoamPlayerMelee();
        }

        // Arena debug particle probe
        if (_getIsArenaMode()
            && _getArenaParticleProbeEnabled()
            && !popupOpen
            && mouse.LeftButton == ButtonState.Pressed
            && prevMouse.LeftButton == ButtonState.Released
            && !_isMouseOverHud())
        {
            _spawnArenaParticleProbe(mouse.X, mouse.Y);
        }

        // Right-click pickup: dropped parts, weapons, limbs, or loot from corpses.
        // Skip if a door was already interacted with this frame.
        if (!popupOpen
            && !doorClickedThisFrame
            && mouse.RightButton == ButtonState.Pressed
            && prevMouse.RightButton == ButtonState.Released
            && _hasPickupTargets()
            && !_isMouseOverHud())
        {
            var worldX = (mouse.X + cameraPx.X) / tileSize;
            var worldY = (mouse.Y + cameraPx.Y) / tileSize;
            var clickPos = new Vector2(worldX, worldY);
            if (!(PickupHandler?.TryLootCorpse(clickPos) ?? false))
                if (!(PickupHandler?.TryPickupDroppedPart(clickPos) ?? false))
                    if (!(PickupHandler?.TryPickupDroppedLimb(clickPos) ?? false))
                        if (!(PickupHandler?.TryPickupDroppedWeapon(clickPos) ?? false))
                            if (!(PickupHandler?.TryPickupFloorChunk(clickPos) ?? false))
                                PickupHandler?.TryPickupPlacedObject(clickPos);
        }

        return doorClickedThisFrame;
    }
}
