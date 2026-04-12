# Settings

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview
Game settings screen. Configures audio volumes, display options (resolution, full screen, V-Sync), and gameplay options (difficulty, tooltips). Inherits directly from `Scene` (not `BaseScene`).

## Core Concepts
- **Sections:** Audio (Master Volume, Music Volume, Effects Volume), Graphics (Full Screen, V-Sync, Resolution), Gameplay (Difficulty, Show Tooltips).
- **Resolutions:** Six preset resolutions: 1280×720, 1366×768, 1600×900, 1920×1080, 2560×1440, 3840×2160.
- **Callbacks:** `Action<int,int>? onResolutionChanged`, `Action<bool>? onFullscreenChanged` injected at construction. Both are nullable — settings can render read-only without callbacks.
- **Sliders:** Volume settings use `Slider` components with default values (Master 0.8, Music 0.7, Effects 0.8).
- **Toggles:** Full Screen and V-Sync use `CheckBox`/toggle controls. V-Sync defaults to `true`.
- **Difficulty:** Dropdown defaulting to "Normal".
- **No GameSettings persistence:** `GameSettings` model (`DungeonTileSize`, `PlayerSpeedPerSecond`, etc.) is a separate Core model. `SettingsScene` does not currently read from or write to `GameSettings` — UI values are not persisted.

## Behaviour
1. `Initialize()`: sets design resolution to `Screen.Width × Screen.Height` with `SceneResolutionPolicy.None`. Sets `ClearColor = Color.Black`. Calls `SetupUI()`.
2. Title table: anchored top with 40px padding. "Settings" label at `FontScale = 3.0f`.
3. Content table: padded `100, 80, 110, 80`. Contains `settingsSection` table.
4. Settings section layout (top to bottom):
   - Master Volume: label + slider (default 0.8)
   - Music Volume: label + slider (default 0.7)
   - Effects Volume: label + slider (default 0.8)
   - **Graphics** section header
   - Full Screen: label + toggle (current value from constructor)
   - V-Sync: label + toggle (default true)
   - Resolution: label + dropdown (6 presets)
   - **Gameplay** section header
   - Difficulty: label + dropdown (default "Normal")
   - Show Tooltips: label + toggle (default true)
5. Back button: anchored bottom with 30px padding. Min size 320×70. Calls `_onBack`.

## Data Model
| Field | Type | Notes |
|---|---|---|
| `_onBack` | `Action` | Return to previous scene |
| `_onResolutionChanged` | `Action<int,int>?` | Callback with (width, height) |
| `_onFullscreenChanged` | `Action<bool>?` | Callback with fullscreen flag |
| `_currentWidth` | `int` | Default 1920 |
| `_currentHeight` | `int` | Default 1080 |
| `_currentFullscreen` | `bool` | Default false |
| `Resolutions` | static array | 6 preset (W, H, Label) tuples |

### GameSettings Model (CoreGameEngine)
| Property | Default | Notes |
|---|---|---|
| `DungeonTileSize` | 40 | Not connected to SettingsScene |
| `DungeonFullscreen` | true | Not connected to SettingsScene |
| `PlayerSpeedPerSecond` | 0.35 | Not connected to SettingsScene |
| `DungeonScrollMargin` | 480 | Not connected to SettingsScene |
| `DungeonZoomMultiplier` | 1.35 | Not connected to SettingsScene |

## Rules & Constraints
- R1: `SettingsScene` extends `Scene` not `BaseScene` — does not use `InitializeMenuScene()` or `CreateMenuUi()`.
- R2: Slider values are not wired to any callback — volume settings are currently display-only.
- R3: V-Sync toggle is displayed but has no callback wired.
- R4: Resolution dropdown selection calls `_onResolutionChanged` only if the callback is non-null.
- R5: Full Screen toggle calls `_onFullscreenChanged` only if the callback is non-null.

## Open Questions
- OQ1: Volume sliders have no persistence callbacks. Are they intended to be wired in a future iteration?
- OQ2: `GameSettings` model in CoreGameEngine is disconnected from `SettingsScene`. Is there a planned integration?
- OQ3: There is also a `DAL/Models/Settings/GameSettings.cs` — two `GameSettings` models exist. Relationship unclear.

## Cross-References
- [MainMenu](../MainMenu/MainMenu.md) — opens Settings via the Settings button
- [GameFlow overview](../README.md) — navigation map
