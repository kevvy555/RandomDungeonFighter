namespace RandomDungeonFighter.CoreGameEngine.Input;

public enum InputAction
{
    // Movement
    MoveUp,
    MoveDown,
    MoveLeft,
    MoveRight,
    TurnLeft,
    TurnRight,
    StrafeLeft,
    StrafeRight,
    Run,
    Jump,
    MoveZUp,
    MoveZDown,
    SpeedUp,
    SpeedDown,

    // Menu / UI
    MenuUp,
    MenuDown,
    MenuLeft,
    MenuRight,
    Confirm,
    Cancel,

    // Gameplay
    ToggleInventory,
    ToggleCombatConditionPanel,
    ToggleWalkTuningPanel,
    OpenCrafting,
    OpenMenu,
    CycleEntryNext,
    CycleEntryPrev,
    DungeonHeadNod,
    LegKickLeft,
    LegKickRight,
    CyclePlayerSwing,

    // Rendering tech toggles (number row)
    ToggleContours,
    ToggleContourMask,
    ToggleDistanceField,
    ToggleFloor,
    ToggleInteriorWalls,
    ToggleExteriorWalls,

    // Debug render component cycling (F-keys)
    MasterDebugToggle,
    CycleEnvironment,
    CycleCreatures,
    CycleBlood,
    CycleCorpses,
    CycleCollision,
    CycleLos,
    CycleCombatDebug,
    ToggleTileCoords,
    ToggleDebugPanel,
    ToggleMiningRaycastDebug,
    ToggleCollisionDiagnostics,

    // Underground debug camera
    DebugZUp,
    DebugZDown,
    DebugCamUp,
    DebugCamDown,
    DebugCamLeft,
    DebugCamRight,
    DebugCamReset,

    // Debug limb inspection (player limb inspector panel)
    ToggleLimbInspectorPanel,
    ToggleHeadTorsoVisibility,
    LimbInspectorPitchUp,
    LimbInspectorPitchDown,
    LimbInspectorRotateLeft,
    LimbInspectorRotateRight,
    LimbInspectorRollLeft,
    LimbInspectorRollRight,
    LimbInspectorToggleSelectedVisibility,
    LimbInspectorResetSelected,
    LimbInspectorResetAll,

    // Debug weapon hold rotation (testing)
    WeaponTestRotateLeft,
    WeaponTestRotateRight
}
