# Debug Render Mode Consolidation - Full Keybind Analysis & Proposal

## 1. Current State: All Keyboard Bindings Across the System

### 1.1 DungeonGameScene - InputAction System (`_input.WasPressed` / `_input.IsPressed`)

These go through `NezInputActionSource` which reads from `InputAction` enum -> `Keys` map.

| InputAction | Mapped Key(s) | Type | What It Does |
|-------------|--------------|------|-------------|
| MoveUp | W, Up | Hold | Player movement |
| MoveDown | S, Down | Hold | Player movement |
| MoveLeft | A, Left | Hold | Player movement |
| MoveRight | D, Right | Hold | Player movement |
| TurnLeft | A, Left | Hold | Player turn (first-person) |
| TurnRight | D, Right | Hold | Player turn (first-person) |
| StrafeLeft | Q | Hold | Player strafe |
| StrafeRight | E | Hold | Player strafe |
| Run | LShift, RShift | Hold | Sprint modifier |
| Jump | Space | Press | Jump |
| MenuUp | Up | Press | Menu navigation |
| MenuDown | Down | Press | Menu navigation |
| MenuLeft | [, Left | Press | Menu navigation |
| MenuRight | ], Right | Press | Menu navigation |
| Confirm | Enter, Space | Press | Menu confirm |
| Cancel | Escape, Back | Press | Menu cancel |
| Retry | T | Press | Retry action |
| HostGame | H | Press | Host multiplayer |
| JoinGame | J | Press | Join multiplayer |
| LeaveGame | L | Press | Leave multiplayer |
| LevelUp | O | Press | Change player layer up |
| LevelDown | L | Press | Change player layer down |
| MoveZUp | T | Press/Hold | Z-axis movement (stairs up, altitude, space Z) |
| MoveZDown | F, H | Press/Hold | Z-axis movement (stairs down, enter underground) |
| ToggleSdf | F1 | Press | **DEAD** - mapped but never consumed |
| ToggleContours | F2 | Press | Toggle contour overlay |
| ToggleMask | F3 | Press | Toggle contour mask |
| ToggleDistanceField | F4 | Press | Toggle distance field overlay |
| ToggleFloor | F5 | Press | Toggle floor tile visibility |
| ToggleInteriorWalls | F6 | Press | Toggle interior wall visibility |
| ToggleExteriorWalls | F7 | Press | Toggle exterior wall visibility |
| TogglePlayer | **F8** | Press | Toggle player sprite visibility |
| SpeedUp | Z | Press | Increase movement speed |
| SpeedDown | X | Press | Decrease movement speed |
| CycleEntryNext | R | Press | Cycle dungeon entry (surface mode) |
| CycleEntryPrev | G | Press | Cycle dungeon entry (surface mode) |

### 1.2 DungeonGameScene - Raw KeyboardState (ProcessKeyboardToggles + other methods)

These bypass the InputAction system entirely and use `keyboard.IsKeyDown(Keys.X) && _prevKeyboard.IsKeyUp(Keys.X)`.

| Key | Type | What It Does |
|-----|------|-------------|
| **F8** | Press | Toggle `RenderModeState.IsDebugMode` + multi-flag debug/graphics switch |
| F9 | Press | Toggle `_showTileCoords` |
| F10 | Press | Toggle `_useGameGraphics` (textured vs debug-coloured tiles) |
| F12 | Press | Toggle `_showDebugWindow` (debug panel with checkboxes) |
| OemPlus (+) | Press | Toggle `_showCombatDebug` |
| OemMinus (-) | Press | Toggle `_showBlood` |
| D0 (0) | Press | Toggle `_showCollisionDebug` |
| D9 (9) | Press | Toggle `_showLosDebug` |
| D7 (7) | Press | Toggle `_showCorpses` |
| I | Press | Toggle inventory popup |
| O | Press | Open crafting (saves state first) |
| Escape | Press | Open save game menu (saves state first) |
| Y | Press | Debug Z-offset up (underground mode) |
| G | Press | Debug Z-offset down (underground mode) |
| R | Press | Reset debug camera offset (underground mode, conditional) |
| U | Hold | Debug camera pan up (underground mode) |
| J | Hold | Debug camera pan down (underground mode) |
| N | Hold | Debug camera pan left (underground mode) |
| K | Hold | Debug camera pan right (underground mode) |

### 1.3 Game1.cs - Global

| Key | Type | What It Does |
|-----|------|-------------|
| F11 | Press | Toggle borderless fullscreen |

### 1.4 ProcessingScene (Crafting Workshop)

Scene-local debug, uses `Nez.Input.IsKeyPressed` directly.

| Key | Type | What It Does |
|-----|------|-------------|
| F1 | Press | Toggle main layout sections debug |
| F2 | Press | Toggle inventory table debug |
| F3 | Press | Toggle processing queue debug |
| F4 | Press | Toggle selected material debug |
| F5 | Press | Toggle center panel debug |
| F6 | Press | Toggle output panel debug |
| F7 | Press | Toggle resource bar debug |
| F8 | Press | Toggle all debug visuals (master) |
| F9 | Press | Show debug info overlay |

### 1.5 AssemblyCanvasScene (Crafting Workshop)

Scene-local, uses raw `KeyboardState`.

| Key | Type | What It Does |
|-----|------|-------------|
| Delete | Press | Delete selected part |
| R | Hold | Rotate selected part counter-clockwise |
| T | Hold | Rotate selected part clockwise |

### 1.6 GameOverScene

| Key | Type | What It Does |
|-----|------|-------------|
| Enter | Press | Return to menu |
| Escape | Press | Return to menu |

---

## 2. Problems Identified

1. **F8 dual-bind conflict**: F8 is bound to both `TogglePlayer` (InputAction system) AND the raw keyboard debug mode toggle. Both fire simultaneously.

2. **Two input systems**: Toggle detection is split between `NezInputActionSource` (InputAction enum) and raw `KeyboardState` with `_prevKeyboard`. This creates confusion, duplication, and the dual-bind bug.

3. **Key conflicts across actions**:
   - **O** = `LevelUp` (InputAction) AND open crafting (raw keyboard)
   - **L** = `LevelDown` AND `LeaveGame` (both InputAction)
   - **T** = `Retry` AND `MoveZUp` (both InputAction)
   - **R** = `CycleEntryNext` (InputAction) AND debug camera reset (raw)
   - **G** = `CycleEntryPrev` (InputAction) AND debug Z-offset down (raw)
   - **J** = `JoinGame` (InputAction) AND debug camera pan (raw)
   - **H** = `MoveZDown` (InputAction, second key) AND `HostGame` (InputAction)

4. **Dead bindings**: `ToggleSdf` (F1) is mapped but never consumed in any scene.

5. **F1-F9 are reused with completely different meanings** in ProcessingScene vs DungeonGameScene, which is fine (different scenes) but worth noting for consistency.

6. **Context-dependent keys not well-isolated**: Underground mode debug camera (U/J/N/K/Y/G/R) uses raw keyboard while surrounding code uses InputAction, making the input handling inconsistent within the same method.

---

## 3. Proposed Unified Key Layout

### 3.1 Design Principles

- **Single input system**: All key detection goes through `NezInputActionSource` / `InputAction` enum
- **F-keys reserved for debug/render controls** in DungeonGameScene
- **No key conflicts** within a single context
- **Three-state component cycling**: Full Graphics -> Debug -> Invisible -> Full Graphics
- **Master toggle on F1**: All Full Graphics <-> All Debug
- **Scene-local overrides are acceptable** (ProcessingScene and AssemblyCanvasScene can keep their own F-key meanings since they're separate scenes)
- **Context-sensitive actions** (underground debug camera) remain context-sensitive but go through InputAction

### 3.2 DungeonGameScene - Debug & Render Controls (F-Keys)

| Key | InputAction | Function | States |
|-----|------------|----------|--------|
| F1 | MasterDebugToggle | All Full Graphics <-> All Debug | Two-way flip |
| F2 | CycleEnvironment | Cycle: Environment (floors, walls, rooms, corridors) | Full Graphics -> Debug -> Invisible |
| F3 | CycleCreatures | Cycle: Creatures (player + monsters) | Full Graphics -> Debug -> Invisible |
| F4 | CycleBlood | Cycle: Blood splatters | Full Graphics -> Debug -> Invisible |
| F5 | CycleCorpses | Cycle: Corpses | Full Graphics -> Debug -> Invisible |
| F6 | CycleCollision | Cycle: Collision shapes | Full Graphics -> Debug -> Invisible |
| F7 | CycleLos | Cycle: Line-of-sight lines | Full Graphics -> Debug -> Invisible |
| F8 | CycleCombatDebug | Cycle: Combat debug info | Full Graphics -> Debug -> Invisible |
| F9 | ToggleTileCoords | Toggle: Tile coordinate labels | On / Off |
| F10 | *(free)* | | |
| F11 | ToggleFullscreen | Fullscreen (Game1.cs - unchanged) | On / Off |
| F12 | ToggleDebugPanel | Debug info panel | On / Off |

### 3.3 DungeonGameScene - Rendering Tech Toggles (Number Keys)

| Key | InputAction | Function |
|-----|------------|----------|
| 1 | ToggleContours | Contour overlay |
| 2 | ToggleContourMask | Contour mask |
| 3 | ToggleDistanceField | Distance field overlay |
| 4 | ToggleFloor | Floor layer visibility |
| 5 | ToggleInteriorWalls | Interior walls visibility |
| 6 | ToggleExteriorWalls | Exterior walls visibility |

*Note: ToggleSdf (previously F1) is removed as it is a dead binding.*

### 3.4 DungeonGameScene - Gameplay Controls

| Key | InputAction | Function |
|-----|------------|----------|
| W / Up | MoveUp | Move forward |
| S / Down | MoveDown | Move backward |
| A / Left | MoveLeft / TurnLeft | Move/turn left |
| D / Right | MoveRight / TurnRight | Move/turn right |
| Q | StrafeLeft | Strafe left |
| E | StrafeRight | Strafe right |
| LShift / RShift | Run | Sprint modifier |
| Space | Jump | Jump |
| T | MoveZUp | Z-axis up (stairs, altitude, space) |
| F | MoveZDown | Z-axis down |
| I | ToggleInventory | Open/close inventory |
| O | OpenCrafting | Open crafting screen |
| Escape | OpenMenu | Save & open menu |
| Z | SpeedUp | Increase movement speed |
| X | SpeedDown | Decrease movement speed |
| R | CycleEntryNext | Cycle dungeon entry forward (surface) |
| G | CycleEntryPrev | Cycle dungeon entry backward (surface) |
| [ | MenuLeft | Menu navigation |
| ] | MenuRight | Menu navigation |

### 3.5 DungeonGameScene - Underground Debug Camera

| Key | InputAction | Function |
|-----|------------|----------|
| U | DebugCamUp | Pan debug camera up (hold) |
| J | DebugCamDown | Pan debug camera down (hold) |
| N | DebugCamLeft | Pan debug camera left (hold) |
| K | DebugCamRight | Pan debug camera right (hold) |
| Y | DebugZUp | Debug Z-offset up |
| G | DebugZDown | Debug Z-offset down (shared with CycleEntryPrev - context-dependent) |
| R | DebugCamReset | Reset debug camera (shared with CycleEntryNext - context-dependent) |

### 3.6 ProcessingScene - Debug (Unchanged, Scene-Local)

| Key | Function |
|-----|----------|
| F1-F7 | Individual section debug toggles |
| F8 | Master debug toggle |
| F9 | Debug info overlay |

### 3.7 AssemblyCanvasScene - Local (Unchanged)

| Key | Function |
|-----|----------|
| Delete | Delete selected part |
| R | Rotate counter-clockwise (hold) |
| T | Rotate clockwise (hold) |

### 3.8 GameOverScene (Unchanged)

| Key | Function |
|-----|----------|
| Enter / Escape | Return to menu |

### 3.9 Game1.cs Global (Unchanged)

| Key | Function |
|-----|----------|
| F11 | Toggle borderless fullscreen |

---

## 4. InputActions to Add

New enum values needed:

```
MasterDebugToggle
CycleEnvironment
CycleCreatures
CycleBlood
CycleCorpses
CycleCollision
CycleLos
CycleCombatDebug
ToggleTileCoords
ToggleDebugPanel
ToggleInventory
OpenCrafting
OpenMenu
DebugCamUp
DebugCamDown
DebugCamLeft
DebugCamRight
DebugZUp
DebugZDown
DebugCamReset
```

## 5. InputActions to Remove

| InputAction | Reason |
|-------------|--------|
| ToggleSdf | Dead - never consumed |
| HostGame | Not used in DungeonGameScene (verify if used elsewhere) |
| JoinGame | Not used in DungeonGameScene (verify if used elsewhere) |
| LeaveGame | Not used in DungeonGameScene (verify if used elsewhere) |
| Retry | Not used in DungeonGameScene (verify if used elsewhere) |
| LevelUp | Replaced by scene-specific handling or merged with MoveZUp context |
| LevelDown | Replaced by scene-specific handling or merged with MoveZDown context |

*Note: HostGame/JoinGame/LeaveGame/Retry should be verified for usage in other scenes before removal.*

## 6. New Core Enum

```csharp
// In Core project
public enum ComponentRenderMode
{
	FullGraphics,
	Debug,
	Invisible
}
```

## 7. Key Conflicts Resolved

| Previous Conflict | Resolution |
|-------------------|-----------|
| F8 dual-bind (TogglePlayer + debug mode) | F8 = CycleCombatDebug only; player is part of CycleCreatures (F3) |
| O = LevelUp + OpenCrafting | O = OpenCrafting only; LevelUp removed (handled by context-specific MoveZUp) |
| L = LevelDown + LeaveGame | Both removed/consolidated |
| T = Retry + MoveZUp | T = MoveZUp only; Retry removed (verify) |
| R/G context overlap | Documented as context-dependent (underground debug vs surface entry cycling) |

## 8. Open Questions

1. **HostGame / JoinGame / LeaveGame / Retry** - are these used anywhere? They look like legacy multiplayer bindings. Can they be removed?
2. **Underground debug camera keys (U/J/N/K)** - these are only useful in underground debug mode. Should they go through InputAction for consistency even though they're context-specific hold keys?
3. **ProcessingScene and AssemblyCanvasScene** - should these also be migrated to the InputAction system in this pass, or is that a separate piece of work? They're isolated scenes with their own input handling.
