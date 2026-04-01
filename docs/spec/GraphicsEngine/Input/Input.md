# Input Mapping

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview

The input layer bridges MonoGame/Nez hardware keyboard state to the `IInputActionSource` abstraction defined in `CoreGameEngine`. This allows all game logic to be input-agnostic — scenes and controllers call `IInputActionSource.IsPressed(InputAction)` without knowing which keys are bound.

## Components

### NezInputActionSource

Implements `CoreGameEngine.Input.IInputActionSource` using `Microsoft.Xna.Framework.Input.Keyboard`.

**Location note:** Two copies exist in the project:
- `RandomDungeonFighter.GraphicsEngine/GameInput/NezInputActionSource.cs`
- `RandomDungeonFighter.GraphicsEngine/Input/NezInputActionSource.cs`

> ⚠️ **Open question:** These appear to be duplicates. One should be deleted or the two should be reconciled. The canonical version is the one registered in `Game1` (confirm which namespace is used there).

**Lifecycle:**
```csharp
public void Update()   // call once per frame; swaps _previous/_current KeyboardState
public bool IsPressed(InputAction action)   // true if any mapped key is down in _current
public bool WasJustPressed(InputAction action)  // true if down in _current but not in _previous
```

`Update()` must be called from the game's `Update` loop before any `IsPressed` / `WasJustPressed` queries.

### Key Bindings

| InputAction | Keys |
|---|---|
| MoveUp | W, ↑ |
| MoveDown | S, ↓ |
| MoveLeft | A, ← |
| MoveRight | D, → |
| TurnLeft | A, ← |
| TurnRight | D, → |
| StrafeLeft | Q |
| StrafeRight | E |
| Run | LeftShift, RightShift |
| Jump | Space |
| MenuUp | ↑ |
| MenuDown | ↓ |
| MenuLeft | [, ← |
| MenuRight | ], → |
| Confirm | Enter, Space |
| Cancel | Escape, Backspace |
| Retry | T |
| HostGame | H |
| JoinGame | J |
| LeaveGame | L |
| LevelUp | O |
| LevelDown | L |
| MoveZUp | R |
| MoveZDown | F |
| CycleEntryNext | R |
| CycleEntryPrev | [ |
| SpeedUp | Z |
| SpeedDown | X |
| ToggleSdf | F1 |
| ToggleContours | F2 |
| ToggleMask | F3 |
| ToggleDistanceField | F4 |
| ToggleFloor | F5 |
| ToggleInteriorWalls | F6 |
| ToggleExteriorWalls | F7 |
| TogglePlayer | F8 |

**Binding conflicts (same key → multiple actions):**

| Key | Actions |
|---|---|
| A / ← | MoveLeft, TurnLeft, MenuLeft |
| D / → | MoveRight, TurnRight, MenuRight |
| R | MoveZUp, CycleEntryNext |
| L | LeaveGame, LevelDown |
| [ | MenuLeft, CycleEntryPrev |
| Space | Jump, Confirm |

> Context determines which action is active — scenes only query the actions relevant to their context.

## Data Model

```
NezInputActionSource : IInputActionSource
  ├── static IReadOnlyDictionary<InputAction, Keys[]> KeyMap  (compile-time constant)
  ├── KeyboardState _previous
  └── KeyboardState _current
```

## Rules & Constraints

- `Update()` must be called exactly once per frame before any `IsPressed` calls.
- The `KeyMap` is immutable at runtime; rebinding keys is not currently supported.
- Key conflicts are resolved by scene context, not by the input source itself.
- `IInputActionSource` is defined in `CoreGameEngine.Input` — `NezInputActionSource` is the only implementation.

## Cross-References

- `CoreGameEngine.Input.IInputActionSource` — the abstraction this implements
- [GraphicsEngine/Scenes/Game1](../Scenes/Game1.md) — creates and registers `NezInputActionSource`
- [GameFlow/DungeonGame](../../GameFlow/DungeonGame/DungeonGame.md) — primary consumer of movement/combat actions
- [GraphicsEngine/Rendering/Rendering.md](../Rendering/Rendering.md) — debug-toggle actions (F1–F8) used by dungeon renderer
