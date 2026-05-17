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
            // Movement (WASD only — arrow keys reserved for limb inspector on the game screen)
            [InputAction.MoveUp]        = [GameKey.W],
            [InputAction.MoveDown]      = [GameKey.S],
            [InputAction.MoveLeft]      = [GameKey.A],
            [InputAction.MoveRight]     = [GameKey.D],
            [InputAction.TurnLeft]      = [GameKey.A],
            [InputAction.TurnRight]     = [GameKey.D],
            [InputAction.StrafeLeft]    = [GameKey.Q],
            [InputAction.StrafeRight]   = [GameKey.E],
            [InputAction.Run]           = [GameKey.LeftShift],
            [InputAction.Jump]          = [GameKey.Space],
            [InputAction.MoveZUp]       = [GameKey.T],
            [InputAction.MoveZDown]     = [GameKey.F],
            [InputAction.SpeedUp]       = [GameKey.OemPlus],
            [InputAction.SpeedDown]     = [GameKey.X],
            [InputAction.DungeonHeadNod] = [GameKey.Z],
            [InputAction.LegKickLeft]  = [GameKey.D3],
            [InputAction.LegKickRight] = [GameKey.D4],
            [InputAction.CyclePlayerSwing] = [GameKey.D5],

            // Menu / UI (arrows reserved for limb inspector; use cluster keys if menu navigation is wired later)
            [InputAction.MenuUp]        = [GameKey.Home],
            [InputAction.MenuDown]      = [GameKey.End],
            [InputAction.Confirm]       = [GameKey.Enter, GameKey.Space],
            [InputAction.Cancel]        = [GameKey.Escape],

            // Gameplay
            [InputAction.ToggleInventory] = [GameKey.I],
            [InputAction.ToggleCombatConditionPanel] = [GameKey.B],
            [InputAction.ToggleWalkTuningPanel] = [GameKey.D0],
            [InputAction.OpenCrafting]    = [GameKey.O],
            [InputAction.OpenMenu]        = [GameKey.Escape],
            [InputAction.CycleEntryNext]  = [GameKey.R],
            [InputAction.CycleEntryPrev]  = [GameKey.G],

            // Rendering tech toggles (number row)
            [InputAction.ToggleContours]      = [GameKey.D1],
            [InputAction.ToggleContourMask]   = [GameKey.D2],
            [InputAction.ToggleDistanceField] = [GameKey.D7],
            [InputAction.ToggleFloor]         = [GameKey.D8],
            [InputAction.ToggleInteriorWalls] = [GameKey.OemMinus],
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
            [InputAction.ToggleMiningRaycastDebug] = [GameKey.D9],
            [InputAction.ToggleCollisionDiagnostics] = [GameKey.F11],

            // Underground debug camera
            [InputAction.DebugZUp]      = [GameKey.Y],
            [InputAction.DebugZDown]    = [GameKey.G],
            [InputAction.DebugCamUp]    = [GameKey.U],
            [InputAction.DebugCamDown]  = [GameKey.J],
            [InputAction.DebugCamLeft]  = [GameKey.N],
            [InputAction.DebugCamRight] = [GameKey.K],
            [InputAction.DebugCamReset] = [GameKey.R],

            // Debug limb inspection (see LimbInspectorPanel)
            [InputAction.ToggleLimbInspectorPanel]   = [GameKey.Delete],
            [InputAction.ToggleHeadTorsoVisibility] = [GameKey.F10],
            [InputAction.LimbInspectorPitchUp]                  = [GameKey.Up],
            [InputAction.LimbInspectorPitchDown]                = [GameKey.Down],
            [InputAction.LimbInspectorRotateLeft]              = [GameKey.Left],
            [InputAction.LimbInspectorRotateRight]             = [GameKey.Right],
            [InputAction.LimbInspectorRollLeft]                = [GameKey.RightShift],
            [InputAction.LimbInspectorRollRight]               = [GameKey.PageDown],
            [InputAction.LimbInspectorToggleSelectedVisibility] = [GameKey.PageUp],
            [InputAction.LimbInspectorResetSelected]            = [GameKey.Insert],
            [InputAction.LimbInspectorResetAll]                 = [GameKey.Back],

            // Weapon hold tilt
            [InputAction.RotateWeaponHoldLeft]                  = [GameKey.OemSemicolon, GameKey.OemOpenBrackets],
            [InputAction.RotateWeaponHoldRight]                 = [GameKey.OemPipe, GameKey.OemCloseBrackets],
        };

    public IReadOnlyDictionary<InputAction, GameKey[]> Bindings => DefaultBindings;
}
