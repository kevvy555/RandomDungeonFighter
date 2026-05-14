using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Nez;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using System;

namespace RandomDungeonFighter.GraphicsEngine.Scenes;

/// <summary>
/// Owns world-click routing for <see cref="DungeonGameScene"/>.
/// Handles door clicks, mining swings, surface dungeon entry selection, free-roam player melee,
/// and pickup right-clicks. Reduces <c>Update()</c> to a single delegating call.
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
    /// door clicks, mining swings, surface entry selection, free-roam melee, and pickups.
    /// </summary>
    /// <returns><c>true</c> if a door was interacted with this frame, preventing pickup on the same click.</returns>
    internal bool ProcessMouseInteractions(MouseState mouse, MouseState prevMouse, bool popupOpen)
    {
        if (popupOpen) return false;

        var cameraPx = _getCameraPx();
        var tileSize = _getTileSize();
        var hoverTile = _getHoverTile();

        var doorClickedThisFrame = false;

        if (_sessionController.IsUndergroundMode)
            doorClickedThisFrame = ProcessUndergroundMode(mouse, prevMouse, cameraPx, tileSize, hoverTile);
        else if (_sessionController.IsSurfaceMode)
            ProcessSurfaceMode(mouse, prevMouse, hoverTile);
        else
            ProcessFreeRoamMode(mouse, prevMouse);

        ProcessPickup(mouse, prevMouse, cameraPx, tileSize, doorClickedThisFrame);

        return doorClickedThisFrame;
    }

    // ── Private mode handlers ────────────────────────────────────────────────

    /// <summary>Handles door right-clicks and routes mining/combat while underground.</summary>
    /// <returns><c>true</c> if a door was clicked this frame.</returns>
    private bool ProcessUndergroundMode(
        MouseState mouse, MouseState prevMouse,
        Vector2 cameraPx, float tileSize, (int X, int Y)? hoverTile)
    {
        var doorClickedThisFrame = false;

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

        DispatchMiningOrCombat(mouse, underground: true, hoverTile);
        return doorClickedThisFrame;
    }

    /// <summary>Handles surface entry tile selection and routes mining/combat on the surface.</summary>
    private void ProcessSurfaceMode(MouseState mouse, MouseState prevMouse, (int X, int Y)? hoverTile)
    {
        if (IsNewLeftClick(mouse, prevMouse) && hoverTile is { } surfTile)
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

        DispatchMiningOrCombat(mouse, underground: false, hoverTile);
    }

    /// <summary>Handles free-roam player melee on a new left-click.</summary>
    private void ProcessFreeRoamMode(MouseState mouse, MouseState prevMouse)
    {
        if (IsNewLeftClick(mouse, prevMouse))
            _processFreeRoamPlayerMelee();
    }

    /// <summary>Routes the current swing to mining or combat depending on the selected swing type.</summary>
    private void DispatchMiningOrCombat(MouseState mouse, bool underground, (int X, int Y)? hoverTile)
    {
        if (_isMiningSwingSelected())
            MiningHandler?.ProcessDigSwing(mouse, underground, hoverTile);
        else
            _processDungeonCombatHold(mouse, underground, hoverTile);
    }

    // ── Pickup ───────────────────────────────────────────────────────────────

    /// <summary>
    /// Checks pickup conditions and dispatches to <see cref="TryPickupAtPosition"/>.
    /// Skipped when a door was already interacted with this frame.
    /// </summary>
    private void ProcessPickup(
        MouseState mouse, MouseState prevMouse,
        Vector2 cameraPx, float tileSize, bool doorClickedThisFrame)
    {
        if (doorClickedThisFrame) return;
        if (mouse.RightButton != ButtonState.Pressed || prevMouse.RightButton != ButtonState.Released) return;
        if (!_hasPickupTargets()) return;
        if (_isMouseOverHud()) return;

        var worldX = (mouse.X + cameraPx.X) / tileSize;
        var worldY = (mouse.Y + cameraPx.Y) / tileSize;
        TryPickupAtPosition(new Vector2(worldX, worldY));
    }

    /// <summary>
    /// Attempts each pickup type in priority order, stopping at the first success.
    /// </summary>
    private void TryPickupAtPosition(Vector2 clickPos)
    {
        if (PickupHandler is null) return;
        if (PickupHandler.TryLootCorpse(clickPos)) return;
        if (PickupHandler.TryPickupDroppedPart(clickPos)) return;
        if (PickupHandler.TryPickupDroppedLimb(clickPos)) return;
        if (PickupHandler.TryPickupDroppedWeapon(clickPos)) return;
        if (PickupHandler.TryPickupFloorChunk(clickPos)) return;
        PickupHandler.TryPickupPlacedObject(clickPos);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    /// <summary>
    /// Returns <c>true</c> on the first frame the left mouse button is pressed and not over the HUD.
    /// </summary>
    private bool IsNewLeftClick(MouseState mouse, MouseState prevMouse)
        => mouse.LeftButton == ButtonState.Pressed
           && prevMouse.LeftButton == ButtonState.Released
           && !_isMouseOverHud();
}
