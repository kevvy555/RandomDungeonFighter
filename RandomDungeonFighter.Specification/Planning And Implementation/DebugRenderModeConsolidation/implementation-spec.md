# Debug Render Mode & Input Consolidation — Implementation Spec

## Overview

This document is the authoritative implementation spec for two tightly related pieces of work:

1. **Unified Input System** — consolidate two parallel keyboard-handling systems into one, introduce per-scene keymaps living in Core, and eliminate all key conflicts.
2. **Component Render Mode System** — replace the ad-hoc collection of render/debug boolean flags with a clean per-component three-state model (`FullGraphics`, `Debug`, `Invisible`), driven by the unified input system.

---

## Goals

- Single source of truth for all key bindings (no more raw `KeyboardState` toggle detection in scenes)
- Per-scene keymaps defined in `CoreGameEngine` as pure data (no engine references)
- `GraphicsEngine` translates engine-agnostic `GameKey` to XNA `Keys` — the only place engine types appear in input
- All debug render toggles on F-keys in the dungeon scene
- Per-component three-state render mode: `FullGraphics → Debug → Invisible → FullGraphics`
- Master toggle (F1) cycles all components between Full Graphics and Debug
- `RenderModeState` removed — replaced by `ComponentRenderState`
- `_prevKeyboard` tracking removed from `DungeonGameScene`
- Legacy dead/multiplayer `InputAction` values removed

---

## Architecture

```
CoreGameEngine
└── Input/
	├── GameKey.cs              — engine-agnostic key identifier enum
	├── InputAction.cs          — all logical actions (updated)
	├── InputModifier.cs        — existing (unchanged)
	├── IInputActionSource.cs   — existing interface (unchanged)
	├── IKeyMap.cs              — new: interface for a scene keymap
	├── KeyBinding.cs           — new: struct pairing GameKey[] to an InputAction
	├── DungeonKeyMap.cs        — new: default dungeon scene bindings
	├── ProcessingKeyMap.cs     — new: default crafting/processing scene bindings
	├── AssemblyKeyMap.cs       — new: default assembly canvas bindings
	├── GlobalKeyMap.cs         — new: global bindings (fullscreen etc.)
	└── ComponentRenderMode.cs  — new: enum FullGraphics / Debug / Invisible

GraphicsEngine
└── Input/
	└── NezInputActionSource.cs — updated: accepts IKeyMap, translates GameKey → XNA Keys
└── Rendering/
	└── ComponentRenderState.cs — new: holds per-component ComponentRenderMode, replaces RenderModeState
└── Scenes/
	└── DungeonGameScene.cs     — updated: all input via _input, all render flags via ComponentRenderState
```

---

## Part 1 — New Core Types

### 1.1 `GameKey.cs`

Engine-agnostic enum covering every physical key used across all scenes. Only keys the game actually uses — not the full keyboard.

```csharp
public enum GameKey
{
	// Letters
	A, D, E, F, G, I, J, K, N, O, Q, R, S, T, U, W, X, Y, Z,

	// Arrows
	Up, Down, Left, Right,

	// Function keys
	F1, F2, F3, F4, F5, F6, F7, F8, F9, F10, F11, F12,

	// Number row
	D1, D2, D3, D4, D5, D6, D7, D8, D9, D0,

	// Symbols / special
	OemPlus, OemMinus, OemOpenBrackets, OemCloseBrackets,

	// Control
	Escape, Enter, Back, Space, Delete,
	LeftShift, RightShift
}
```

### 1.2 `IKeyMap.cs`

```csharp
public interface IKeyMap
{
	IReadOnlyDictionary<InputAction, GameKey[]> Bindings { get; }
}
```

### 1.3 `ComponentRenderMode.cs`

```csharp
/// <summary>
/// Three-state render mode for a single visual component.
/// Cycle order: FullGraphics -> Debug -> Invisible -> FullGraphics
/// </summary>
public enum ComponentRenderMode
{
	FullGraphics,
	Debug,
	Invisible
}
```

### 1.4 `InputAction.cs` — Full Updated Enum

Remove legacy values. Add all new actions.

**Removed (dead or legacy multiplayer):**
- `ToggleSdf` — dead binding, never consumed
- `HostGame` — legacy multiplayer
- `JoinGame` — legacy multiplayer
- `LeaveGame` — legacy multiplayer
- `Retry` — legacy, conflicts with MoveZUp
- `LevelUp` — replaced by context-specific MoveZUp handling
- `LevelDown` — replaced by context-specific MoveZDown handling

**Added (debug render):**
- `MasterDebugToggle`
- `CycleEnvironment`
- `CycleCreatures`
- `CycleBlood`
- `CycleCorpses`
- `CycleCollision`
- `CycleLos`
- `CycleCombatDebug`
- `ToggleTileCoords`
- `ToggleDebugPanel`

**Added (gameplay — previously raw keyboard only):**
- `ToggleInventory`
- `OpenCrafting`
- `OpenMenu`

**Added (underground debug camera):**
- `DebugCamUp`
- `DebugCamDown`
- `DebugCamLeft`
- `DebugCamRight`
- `DebugZUp`
- `DebugZDown`
- `DebugCamReset`

**Added (rendering tech — previously raw keyboard only):**
- `ToggleContours`       (was F2 InputAction — rename keeps same meaning)
- `ToggleContourMask`    (was ToggleMask)
- `ToggleDistanceField`  (unchanged name)
- `ToggleFloor`          (unchanged name)
- `ToggleInteriorWalls`  (unchanged name)
- `ToggleExteriorWalls`  (unchanged name)

**Retained (unchanged):**
- `MoveUp`, `MoveDown`, `MoveLeft`, `MoveRight`
- `TurnLeft`, `TurnRight`, `StrafeLeft`, `StrafeRight`
- `Run`, `Jump`
- `MenuUp`, `MenuDown`, `MenuLeft`, `MenuRight`
- `Confirm`, `Cancel`
- `MoveZUp`, `MoveZDown`
- `SpeedUp`, `SpeedDown`
- `CycleEntryNext`, `CycleEntryPrev`
- `TogglePlayer` — **repurposed**: now part of `CycleCreatures`, but retained for `TogglePlayer` on its own if needed. To be confirmed during implementation.

---

## Part 2 — Per-Scene Keymaps in Core

### 2.1 `DungeonKeyMap.cs`

#### Debug & Render (F-Keys)

| InputAction | GameKey | Hold? | Notes |
|-------------|---------|-------|-------|
| MasterDebugToggle | F1 | No | All FullGraphics <-> All Debug (cycles) |
| CycleEnvironment | F2 | No | FullGraphics -> Debug -> Invisible |
| CycleCreatures | F3 | No | FullGraphics -> Debug -> Invisible |
| CycleBlood | F4 | No | FullGraphics -> Debug -> Invisible |
| CycleCorpses | F5 | No | FullGraphics -> Debug -> Invisible |
| CycleCollision | F6 | No | FullGraphics -> Debug -> Invisible |
| CycleLos | F7 | No | FullGraphics -> Debug -> Invisible |
| CycleCombatDebug | F8 | No | FullGraphics -> Debug -> Invisible |
| ToggleTileCoords | F9 | No | On / Off |
| *(free)* | F10 | — | Reserved |
| *(global)* | F11 | — | Fullscreen — handled in Game1.cs, not in keymap |
| ToggleDebugPanel | F12 | No | On / Off |

#### Rendering Tech (Number Row)

| InputAction | GameKey | Hold? |
|-------------|---------|-------|
| ToggleContours | D1 | No |
| ToggleContourMask | D2 | No |
| ToggleDistanceField | D3 | No |
| ToggleFloor | D4 | No |
| ToggleInteriorWalls | D5 | No |
| ToggleExteriorWalls | D6 | No |

#### Gameplay

| InputAction | GameKey(s) | Hold? |
|-------------|-----------|-------|
| MoveUp | W, Up | Yes |
| MoveDown | S, Down | Yes |
| MoveLeft | A, Left | Yes |
| MoveRight | D, Right | Yes |
| TurnLeft | A, Left | Yes |
| TurnRight | D, Right | Yes |
| StrafeLeft | Q | Yes |
| StrafeRight | E | Yes |
| Run | LeftShift, RightShift | Yes |
| Jump | Space | No |
| MoveZUp | T | Yes/No (context) |
| MoveZDown | F | Yes/No (context) |
| SpeedUp | Z | No |
| SpeedDown | X | No |
| CycleEntryNext | R | No |
| CycleEntryPrev | G | No |
| ToggleInventory | I | No |
| OpenCrafting | O | No |
| OpenMenu | Escape | No |
| MenuLeft | OemOpenBrackets, Left | No |
| MenuRight | OemCloseBrackets, Right | No |
| Confirm | Enter, Space | No |
| Cancel | Escape, Back | No |

#### Underground Debug Camera (only active in underground mode)

| InputAction | GameKey | Hold? | Notes |
|-------------|---------|-------|-------|
| DebugZUp | Y | No | Shift view up one Z-level |
| DebugZDown | G | No | Shift view down one Z-level (context: G = CycleEntryPrev on surface, DebugZDown underground) |
| DebugCamUp | U | Yes | Pan camera up |
| DebugCamDown | J | Yes | Pan camera down |
| DebugCamLeft | N | Yes | Pan camera left |
| DebugCamRight | K | Yes | Pan camera right |
| DebugCamReset | R | No | Reset offset (context: R = CycleEntryNext on surface, conditional reset underground) |

> **Note on R and G context overlap:** R and G remain context-dependent. In underground mode, R resets debug camera only if an offset is active (`_debugZOffset != 0 || _debugCameraOffsetTiles != Vector2.Zero`); otherwise falls through to normal behaviour. G is DebugZDown underground and CycleEntryPrev on surface. This is acceptable — the contexts are mutually exclusive game modes. The `DungeonGameScene` input processing code handles this context switching exactly as it does today, but now reads from `_input.WasPressed(InputAction.X)` rather than raw keyboard.

### 2.2 `ProcessingKeyMap.cs`

| InputAction | GameKey | What It Does |
|-------------|---------|-------------|
| *(scene-local F1–F9 debug)* | F1–F9 | These remain Nez `Input.IsKeyPressed` in ProcessingScene for now — see migration note below |

> **Migration note:** ProcessingScene and AssemblyCanvasScene are self-contained scenes with their own debug controls that do not interact with DungeonGameScene. Migrating them to the InputAction system is worthwhile but is **deferred to a separate pass** to keep this piece of work scoped. They will each get a keymap stub created now but not wired up.

### 2.3 `AssemblyKeyMap.cs`

| InputAction | GameKey | Hold? | What It Does |
|-------------|---------|-------|-------------|
| *(deferred)* | Delete | No | Delete selected part |
| *(deferred)* | R | Yes | Rotate counter-clockwise |
| *(deferred)* | T | Yes | Rotate clockwise |

### 2.4 `GlobalKeyMap.cs`

F11 fullscreen stays in `Game1.cs` raw keyboard handling. GlobalKeyMap is a stub for future use (e.g., screenshot, quit).

---

## Part 3 — Updated `NezInputActionSource`

Currently takes no constructor arguments and has a static hardcoded `KeyMap`.

**Changes:**
- Accept `IKeyMap` in constructor
- Maintain an internal `Dictionary<GameKey, Keys> _xnaKeyMap` that translates `GameKey` → XNA `Keys`
- `IsPressed` and `WasPressed` now: look up `InputAction` → `GameKey[]` from the scene's keymap, then translate each `GameKey` → XNA `Keys`, then check `KeyboardState`

```csharp
public sealed class NezInputActionSource : IInputActionSource
{
	private static readonly IReadOnlyDictionary<GameKey, Keys> XnaKeyMap = new Dictionary<GameKey, Keys>
	{
		[GameKey.W] = Keys.W,
		[GameKey.A] = Keys.A,
		// ... all GameKey values mapped to XNA Keys
	};

	private readonly IKeyMap _keyMap;
	private KeyboardState _previous;
	private KeyboardState _current;

	public NezInputActionSource(IKeyMap keyMap) => _keyMap = keyMap;
	// ...
}
```

`DungeonGameScene` construction becomes:
```csharp
private readonly NezInputActionSource _input = new(new DungeonKeyMap());
```

---

## Part 4 — `ComponentRenderState` in GraphicsEngine

Replaces `RenderModeState`. Holds the current `ComponentRenderMode` for each renderable component. Non-static — instantiated per scene.

```csharp
public sealed class ComponentRenderState
{
	public ComponentRenderMode Environment { get; set; } = ComponentRenderMode.FullGraphics;
	public ComponentRenderMode Creatures   { get; set; } = ComponentRenderMode.FullGraphics;
	public ComponentRenderMode Blood       { get; set; } = ComponentRenderMode.FullGraphics;
	public ComponentRenderMode Corpses     { get; set; } = ComponentRenderMode.FullGraphics;
	public ComponentRenderMode Collision   { get; set; } = ComponentRenderMode.FullGraphics;
	public ComponentRenderMode Los         { get; set; } = ComponentRenderMode.FullGraphics;
	public ComponentRenderMode CombatDebug { get; set; } = ComponentRenderMode.FullGraphics;

	public bool ShowTileCoords { get; set; } = false;
	public bool ShowDebugPanel { get; set; } = false;

	// Rendering tech toggles (not three-state — on/off only)
	public bool ShowContours      { get; set; } = false;
	public bool ShowContourMask   { get; set; } = false;
	public bool ShowDistanceField { get; set; } = false;
	public bool ShowFloor         { get; set; } = true;
	public bool ShowInteriorWalls { get; set; } = true;
	public bool ShowExteriorWalls { get; set; } = true;

	public static ComponentRenderMode Cycle(ComponentRenderMode current)
		=> current switch
		{
			ComponentRenderMode.FullGraphics => ComponentRenderMode.Debug,
			ComponentRenderMode.Debug        => ComponentRenderMode.Invisible,
			ComponentRenderMode.Invisible    => ComponentRenderMode.FullGraphics,
			_                                => ComponentRenderMode.FullGraphics
		};

	/// <summary>
	/// F1 master toggle: if all components are FullGraphics, set all to Debug.
	/// Otherwise set all to FullGraphics.
	/// </summary>
	public void ApplyMasterToggle()
	{
		bool allFull = Environment == ComponentRenderMode.FullGraphics
					&& Creatures   == ComponentRenderMode.FullGraphics
					&& Blood       == ComponentRenderMode.FullGraphics
					&& Corpses     == ComponentRenderMode.FullGraphics
					&& Collision   == ComponentRenderMode.FullGraphics
					&& Los         == ComponentRenderMode.FullGraphics
					&& CombatDebug == ComponentRenderMode.FullGraphics;

		var target = allFull ? ComponentRenderMode.Debug : ComponentRenderMode.FullGraphics;
		Environment = Creatures = Blood = Corpses = Collision = Los = CombatDebug = target;
	}
}
```

---

## Part 5 — `DungeonGameScene` Changes

### Remove
- `_prevKeyboard` field and all `_prevKeyboard.IsKeyUp(...)` checks
- `_useGameGraphics` field (replaced by `_renderState.Environment`)
- `_showBlood` field (replaced by `_renderState.Blood`)
- `_showCombatDebug` field (replaced by `_renderState.CombatDebug`)
- `_showCollisionDebug` field (replaced by `_renderState.Collision`)
- `_showLosDebug` field (replaced by `_renderState.Los`)
- `_showCorpses` field (replaced by `_renderState.Corpses`)
- `_showTileCoords` field (replaced by `_renderState.ShowTileCoords`)
- `RenderModeState.IsDebugMode` references (replaced by `_renderState.Creatures`)
- `ProcessKeyboardToggles(KeyboardState keyboard)` method (replaced by unified input calls)

### Add
- `private readonly ComponentRenderState _renderState = new();`
- `private readonly NezInputActionSource _input = new(new DungeonKeyMap());` (update existing `new()`)
- New `ProcessDebugRenderToggles()` method — all reads via `_input.WasPressed(InputAction.X)`

### Updated `ProcessDebugRenderToggles()`

```csharp
private void ProcessDebugRenderToggles()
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

	if (_input.WasPressed(InputAction.ToggleDebugPanel))
	{
		_renderState.ShowDebugPanel = !_renderState.ShowDebugPanel;
		if (!_renderState.ShowDebugPanel) _debugViewLayer = -1;
		_debugWindowRoot?.SetVisible(_renderState.ShowDebugPanel);
		_debugStatusPanel?.SetVisible(_renderState.ShowDebugPanel);
	}

	if (_input.WasPressed(InputAction.ToggleContours))
		_renderState.ShowContours = !_renderState.ShowContours;

	if (_input.WasPressed(InputAction.ToggleContourMask))
		_renderState.ShowContourMask = !_renderState.ShowContourMask;

	if (_input.WasPressed(InputAction.ToggleDistanceField))
		_renderState.ShowDistanceField = !_renderState.ShowDistanceField;

	if (_input.WasPressed(InputAction.ToggleFloor))
		_renderState.ShowFloor = !_renderState.ShowFloor;

	if (_input.WasPressed(InputAction.ToggleInteriorWalls))
		_renderState.ShowInteriorWalls = !_renderState.ShowInteriorWalls;

	if (_input.WasPressed(InputAction.ToggleExteriorWalls))
		_renderState.ShowExteriorWalls = !_renderState.ShowExteriorWalls;
}
```

### Render Callsites

Every current callsite that branches on `_useGameGraphics`, `_showBlood`, `RenderModeState.IsDebugMode` etc. is updated to read from `_renderState`:

| Old Flag | New Expression |
|----------|---------------|
| `_useGameGraphics` | `_renderState.Environment == ComponentRenderMode.FullGraphics` |
| `!_useGameGraphics` | `_renderState.Environment == ComponentRenderMode.Debug` |
| `_showBlood` | `_renderState.Blood != ComponentRenderMode.Invisible` |
| `_showCorpses` | `_renderState.Corpses != ComponentRenderMode.Invisible` |
| `_showCollisionDebug` | `_renderState.Collision == ComponentRenderMode.Debug` |
| `_showLosDebug` | `_renderState.Los == ComponentRenderMode.Debug` |
| `_showCombatDebug` | `_renderState.CombatDebug == ComponentRenderMode.Debug` |
| `_showTileCoords` | `_renderState.ShowTileCoords` |
| `RenderModeState.IsDebugMode` | `_renderState.Creatures == ComponentRenderMode.Debug` |

### `ProcessInventoryAndMenuKeys` — Move to `_input`

```csharp
private void ProcessInventoryAndMenuKeys()
{
	if (_input.WasPressed(InputAction.ToggleInventory))
		_inventoryPopup?.Toggle();

	if (_input.WasPressed(InputAction.OpenCrafting))
	{
		_monsterService?.PersistToDigState(_sessionController.CurrentDigState);
		_sessionController.SaveSnapshot();
		_onOpenCrafting?.Invoke();
	}

	if (_input.WasPressed(InputAction.OpenMenu))
	{
		_monsterService?.PersistToDigState(_sessionController.CurrentDigState);
		_sessionController.SaveSnapshot();
		_onOpenSaveGame?.Invoke();
	}
}
```

### `ProcessMovementInput` Underground Camera — Move to `_input`

The context-sensitive underground debug camera block moves from raw `Keys` checks to:

```csharp
if (_input.WasPressed(InputAction.DebugZUp))   { _debugZOffset++; _debugMapDirty = true; }
if (_input.WasPressed(InputAction.DebugZDown)) { _debugZOffset--; _debugMapDirty = true; }
if (_input.IsPressed(InputAction.DebugCamUp))    _debugCameraOffsetTiles.Y -= DebugCameraSpeed * Time.DeltaTime;
if (_input.IsPressed(InputAction.DebugCamDown))  _debugCameraOffsetTiles.Y += DebugCameraSpeed * Time.DeltaTime;
if (_input.IsPressed(InputAction.DebugCamLeft))  _debugCameraOffsetTiles.X -= DebugCameraSpeed * Time.DeltaTime;
if (_input.IsPressed(InputAction.DebugCamRight)) _debugCameraOffsetTiles.X += DebugCameraSpeed * Time.DeltaTime;

var resetPressed = _input.WasPressed(InputAction.DebugCamReset);
if (resetPressed && (_debugZOffset != 0 || _debugCameraOffsetTiles != Vector2.Zero))
{
	_debugZOffset = 0;
	_debugCameraOffsetTiles = Vector2.Zero;
	_debugMap = null;
	_debugMapDirty = false;
	rConsumedByDebug = true;
}
```

---

## Part 6 — `RenderModeState` Removal

`RenderModeState.cs` is deleted. Any renderer (e.g., `MonsterRenderer`) that currently reads `RenderModeState.IsDebugMode` must be updated to receive the mode via a passed-in parameter or accessor delegate, consistent with how other render flags are already passed (e.g., `getShowBlood: () => _showBlood` pattern).

---

## Implementation Order

1. Add `GameKey.cs` to `CoreGameEngine/Input/`
2. Add `ComponentRenderMode.cs` to `CoreGameEngine/Input/`
3. Update `InputAction.cs` — remove dead values, add all new values
4. Add `IKeyMap.cs` to `CoreGameEngine/Input/`
5. Add `DungeonKeyMap.cs` to `CoreGameEngine/Input/`
6. Add stub `ProcessingKeyMap.cs` and `AssemblyKeyMap.cs` to `CoreGameEngine/Input/`
7. Update `NezInputActionSource.cs` — accept `IKeyMap`, add `GameKey → XNA Keys` translation map
8. Add `ComponentRenderState.cs` to `GraphicsEngine/Rendering/`
9. Update `DungeonGameScene.cs` — wire `_input = new NezInputActionSource(new DungeonKeyMap())`, add `_renderState`, add `ProcessDebugRenderToggles()`, update all render callsites, remove `_prevKeyboard`, migrate `ProcessInventoryAndMenuKeys` and underground camera to `_input`
10. Update `MonsterRenderer.cs` and any other renderer reading `RenderModeState.IsDebugMode`
11. Delete `RenderModeState.cs`
12. Build and verify
13. Update this spec and keybind analysis doc to mark complete

---

## Files Changed

| File | Action |
|------|--------|
| `CoreGameEngine/Input/GameKey.cs` | Create |
| `CoreGameEngine/Input/ComponentRenderMode.cs` | Create |
| `CoreGameEngine/Input/InputAction.cs` | Modify |
| `CoreGameEngine/Input/IKeyMap.cs` | Create |
| `CoreGameEngine/Input/DungeonKeyMap.cs` | Create |
| `CoreGameEngine/Input/ProcessingKeyMap.cs` | Create (stub) |
| `CoreGameEngine/Input/AssemblyKeyMap.cs` | Create (stub) |
| `GraphicsEngine/Input/NezInputActionSource.cs` | Modify |
| `GraphicsEngine/Rendering/ComponentRenderState.cs` | Create |
| `GraphicsEngine/Rendering/RenderModeState.cs` | Delete |
| `GraphicsEngine/Scenes/DungeonGameScene.cs` | Modify (significant) |
| `GraphicsEngine/Rendering/MonsterRenderer.cs` | Modify (minor) |

---

## Out of Scope (Deferred)

- ProcessingScene input migration to InputAction system
- AssemblyCanvasScene input migration to InputAction system
- Key rebinding UI / settings screen
- `InputModifier` (Shift+key) combos
