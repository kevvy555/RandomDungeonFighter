using System.Collections.Generic;

namespace RandomDungeonFighter.CoreGameEngine.Input;

/// <summary>
/// Default key bindings for the dungeon gameplay scene.
/// </summary>
public sealed class DungeonKeyMap : IKeyMap
{
    private static readonly IReadOnlyDictionary<InputAction, GameKey[]> DefaultBindings =
        new Dictionary<InputAction, GameKey[]>
        {
            // Movement
            [InputAction.MoveUp]        = [GameKey.W, GameKey.Up],
            [InputAction.MoveDown]      = [GameKey.S, GameKey.Down],
            [InputAction.MoveLeft]      = [GameKey.A, GameKey.Left],
            [InputAction.MoveRight]     = [GameKey.D, GameKey.Right],
            [InputAction.TurnLeft]      = [GameKey.A, GameKey.Left],
            [InputAction.TurnRight]     = [GameKey.D, GameKey.Right],
            [InputAction.StrafeLeft]    = [GameKey.Q],
            [InputAction.StrafeRight]   = [GameKey.E],
            [InputAction.Run]           = [GameKey.LeftShift, GameKey.RightShift],
            [InputAction.Jump]          = [GameKey.Space],
            [InputAction.MoveZUp]       = [GameKey.T],
            [InputAction.MoveZDown]     = [GameKey.F],
            [InputAction.SpeedUp]       = [GameKey.Z],
            [InputAction.SpeedDown]     = [GameKey.X],

            // Menu / UI
            [InputAction.MenuUp]        = [GameKey.Up],
            [InputAction.MenuDown]      = [GameKey.Down],
            [InputAction.MenuLeft]      = [GameKey.OemOpenBrackets, GameKey.Left],
            [InputAction.MenuRight]     = [GameKey.OemCloseBrackets, GameKey.Right],
            [InputAction.Confirm]       = [GameKey.Enter, GameKey.Space],
            [InputAction.Cancel]        = [GameKey.Escape, GameKey.Back],

            // Gameplay
            [InputAction.ToggleInventory] = [GameKey.I],
            [InputAction.OpenCrafting]    = [GameKey.O],
            [InputAction.OpenMenu]        = [GameKey.Escape],
            [InputAction.CycleEntryNext]  = [GameKey.R],
            [InputAction.CycleEntryPrev]  = [GameKey.G],

            // Rendering tech toggles (number row)
            [InputAction.ToggleContours]      = [GameKey.D1],
            [InputAction.ToggleContourMask]   = [GameKey.D2],
            [InputAction.ToggleDistanceField] = [GameKey.D3],
            [InputAction.ToggleFloor]         = [GameKey.D4],
            [InputAction.ToggleInteriorWalls] = [GameKey.D5],
            [InputAction.ToggleExteriorWalls] = [GameKey.D6],

            // Debug render component cycling (F-keys)
            [InputAction.MasterDebugToggle] = [GameKey.F1],
            [InputAction.CycleEnvironment]  = [GameKey.F2],
            [InputAction.CycleCreatures]    = [GameKey.F3],
            [InputAction.CycleBlood]        = [GameKey.F4],
            [InputAction.CycleCorpses]      = [GameKey.F5],
            [InputAction.CycleCollision]    = [GameKey.F6],
            [InputAction.CycleLos]          = [GameKey.F7],
            [InputAction.CycleCombatDebug]  = [GameKey.F8],
            [InputAction.ToggleTileCoords]  = [GameKey.F9],
            [InputAction.ToggleDebugPanel]  = [GameKey.F12],

            // Underground debug camera
            [InputAction.DebugZUp]      = [GameKey.Y],
            [InputAction.DebugZDown]    = [GameKey.G],
            [InputAction.DebugCamUp]    = [GameKey.U],
            [InputAction.DebugCamDown]  = [GameKey.J],
            [InputAction.DebugCamLeft]  = [GameKey.N],
            [InputAction.DebugCamRight] = [GameKey.K],
            [InputAction.DebugCamReset] = [GameKey.R],

            // Debug limb inspection
            [InputAction.ToggleHeadTorsoVisibility] = [GameKey.F10],
            [InputAction.DebugArmRotationUp]        = [GameKey.PageUp],
            [InputAction.DebugArmRotationDown]      = [GameKey.PageDown],
            [InputAction.DebugArmPitchUp]           = [GameKey.Home],
            [InputAction.DebugArmPitchDown]         = [GameKey.End],
            [InputAction.DebugArmReset]             = [GameKey.Insert],
        };

    public IReadOnlyDictionary<InputAction, GameKey[]> Bindings => DefaultBindings;
}
