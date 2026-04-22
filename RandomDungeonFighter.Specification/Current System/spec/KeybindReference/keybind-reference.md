# Keybind Reference

**Last updated:** April 2026
**Branch:** ImplementCrafting
**Scope:** All scenes — authoritative reference derived from `DungeonKeyMap`, `ProcessingKeyMap`, `AssemblyKeyMap`, and raw scene input handlers.

---

## Architecture Overview

Key bindings are owned by **Core** (`RandomDungeonFighter.CoreGameEngine.Input`).
Translation to physical keys and reading of actual keyboard state is done by **GraphicsEngine** (`NezInputActionSource`).

| Layer | Responsibility |
|---|---|
| `InputAction` enum | Logical action names, engine-agnostic |
| `IKeyMap` | Contract for per-scene binding dictionaries |
| `DungeonKeyMap` | Bindings for the dungeon gameplay scene |
| `ProcessingKeyMap` | Bindings for the crafting/processing scene (stub, partially migrated) |
| `AssemblyKeyMap` | Bindings for the assembly canvas scene (stub, partially migrated) |
| `NezInputActionSource` | Translates `GameKey` → XNA `Keys`, polls keyboard state |
| `Game1.cs` | F11 fullscreen toggle — handled globally, not via keymap |

---

## Dungeon Scene (`DungeonGameScene`)

### Movement

| Key(s) | Action | Notes |
|---|---|---|
| `W` / `Up Arrow` | Move Up | |
| `S` / `Down Arrow` | Move Down | |
| `A` / `Left Arrow` | Move Left / Turn Left | |
| `D` / `Right Arrow` | Move Right / Turn Right | |
| `Q` | Strafe Left | |
| `E` | Strafe Right | |
| `Left Shift` / `Right Shift` | Run | Held |
| `Space` | Jump | Noit working|
| `T` | Move Z Up (ascend surface level) | Disabled in arena mode.|
| `F` | Move Z Down / Enter hole | Disabled in arena mode.|
| `Z` | Speed Up | |
| `X` | Speed Down | |

### Gameplay

| Key(s) | Action | Notes |
|---|---|---|
| `I` | Toggle Inventory | |
| `O` | Open Crafting | Disabled in arena mode. |
| `Escape` | Open Menu / Cancel |Disabled in arena mode. |
| `R` | Cycle Entry Next (surface dungeon entry) | Also used as Debug Camera Reset in underground mode | Disabled in arena mode.|
| `G` | Cycle Entry Prev (surface dungeon entry) | Also used as Debug Z Down in underground mode | Disabled in arena mode.|

### Menu / UI Navigation

| Key(s) | Action | Notes |
|---|---|---|
| `Up Arrow` | Menu Up | |
| `Down Arrow` | Menu Down | |
| `[` / `Left Arrow` | Menu Left | |
| `]` / `Right Arrow` | Menu Right | |
| `Enter` / `Space` | Confirm | |
| `Escape` / `Backspace` | Cancel | |

### Debug — Render Component Cycling (F-Keys)

Each of these cycles the named component through three states: **Full Graphics → Debug → Invisible → Full Graphics**.

| Key | Action | Component Affected | N0tes |
|---|---|---|
| `F1` | Master Debug Toggle | Cycles ALL components together between Full Graphics and Debug |
| `F2` | Cycle Environment | Rooms, corridors, tiles |
| `F3` | Cycle Creatures | Live monsters and the player |
| `F4` | Cycle Blood | Blood splatter |
| `F5` | Cycle Corpses | Dead monster bodies |
| `F6` | Cycle Collision | Collision geometry overlays | Only showing for character|
| `F7` | Cycle Line of Sight | LOS lines between monsters/player and environment | Not working|
| `F8` | Cycle Combat Debug | Combat debug overlays |123456
| `F9` | Toggle Tile Coordinates | Shows/hides tile coordinate labels |
| `F12` | Toggle Debug Panel | Shows/hides the debug status info panel |

> **F10** — unbound in the keymap (available for future use).
> **F11** — reserved globally for fullscreen toggle (see Global section below).

### Debug — Rendering Tech Toggles (Number Row)

These toggle individual rendering pipeline features on/off. Used for visual development and debugging of the render stack.

| Key | Action |
|---|---|
| `1` | Toggle Contours |
| `2` | Toggle Contour Mask |
| `3` | Toggle Distance Field |
| `4` | Toggle Floor |
| `5` | Toggle Interior Walls |
| `6` | Toggle Exterior Walls |

### Debug — Underground Camera (Active only in Underground Mode)

Used when the player is in underground/dungeon mode to navigate the debug camera independently of the player.

| Key | Action | Type |
|---|---|---|
| `Y` | Debug Z Up (view layer above) | Press |
| `G` | Debug Z Down (view layer below) | Press |
| `U` | Debug Camera Move Up | Held |
| `J` | Debug Camera Move Down | Held |
| `N` | Debug Camera Move Left | Held |
| `K` | Debug Camera Move Right | Held |
| `R` | Debug Camera Reset (resets offset and Z) | Press |

> Note: `G` and `R` are shared with the surface entry cycling actions. The underground camera branch only activates when `IsUndergroundMode` is true, so there is no conflict at runtime.

---

## Crafting / Processing Scene (`ProcessingScene`)

> **Status:** Partially migrated. `ProcessingKeyMap` is registered in Core but the scene still handles some keys directly via raw `KeyboardState`. Full migration is deferred.

| Key(s) | Action | Source |
|---|---|---|
| `Enter` | Confirm | `ProcessingKeyMap` |
| `Escape` | Cancel | `ProcessingKeyMap` |
| Scene-specific F-keys | Debug section toggles | Raw keyboard (not yet in keymap) |

---

## Assembly Canvas Scene (`AssemblyCanvasScene`)

> **Status:** Partially migrated. `AssemblyKeyMap` is registered in Core but the scene still handles keys directly via raw `KeyboardState`. Full migration is deferred.

| Key(s) | Action | Source |
|---|---|---|
| `Enter` | Confirm | `AssemblyKeyMap` |
| `Escape` | Cancel | `AssemblyKeyMap` |
| `Delete` | Delete selected part | Raw keyboard |
| `R` | Rotate part | Raw keyboard |
| `T` | Toggle something | Raw keyboard |

---

## Global (All Scenes — `Game1.cs`)

| Key | Action | Notes |
|---|---|---|
| `F11` | Toggle Borderless Fullscreen | Handled in `Game1.Update()`, not via keymap |

---

## Key Conflicts / Shared Bindings

| Key | Scenes / Contexts | Actions |
|---|---|---|
| `G` | Dungeon surface mode | Cycle Entry Prev |
| `G` | Dungeon underground mode | Debug Z Down |
| `R` | Dungeon surface mode | Cycle Entry Next |
| `R` | Dungeon underground mode | Debug Camera Reset |
| `Escape` | Dungeon | Open Menu |
| `Escape` | All scenes | Cancel |
| `Up/Down/Left/Right` | Dungeon | Movement AND Menu navigation |

> These conflicts are safe at runtime because the underground camera branch is gated behind `IsUndergroundMode`, and menu navigation only activates when a menu/popup is open.

---

## Unbound / Reserved Keys

| Key | Status |
|---|---|
| `F10` | Unbound — available for future use |
| `F11` | Reserved — global fullscreen toggle |

---

## Migration Status

| Scene | Keymap | Status |
|---|---|---|
| `DungeonGameScene` | `DungeonKeyMap` | Fully migrated — all input via `NezInputActionSource` |
| `ProcessingScene` | `ProcessingKeyMap` (stub) | Partially migrated — F-key debug still raw |
| `AssemblyCanvasScene` | `AssemblyKeyMap` (stub) | Not migrated — all input still raw |
| `MainMenuScene` | None | No key input beyond Nez UI |
| `ArenaSetupScene` | None | No key input detected |
