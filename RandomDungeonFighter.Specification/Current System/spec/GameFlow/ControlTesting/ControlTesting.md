# Control Testing

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview

Developer test harness for UI controls. Provides three sub-scenes that exercise `AtlasTextButton`, `AtlasSelectBox`, and other reusable controls independently of game logic. Reachable from the Main Menu via the "Control Testing" button.

> ⚠️ This is a developer/debug feature. It is exposed in production builds via the Main Menu. See OQ1.

## Scenes

### ControlTestingScene

Navigation hub for the test harness. Offers buttons to launch `ButtonTestingScene` or `SelectBoxTestingScene`, and a Back button to return to `MainMenuScene`.

**Constructor:**
```csharp
ControlTestingScene(Action onBack, Action onButtonTesting, Action onSelectBoxTesting)
```

**UI layout:**
- Full-screen `Table`, centred.
- Three `AtlasTextButton` controls: "Button Testing", "Select Box Testing", "Back".
- Uses `ForgeAtlas` for button styling; font index default.
- Button text colour: `Color(230, 215, 181)`; shadow colour: `Color(46, 30, 3)`; shadow offset: `(3, 3)`.

---

### ButtonTestingScene

Renders a grid of `AtlasTextButton` instances in various states (normal, hover, checked/selected) to validate button skin, 9-slice rendering, and click callbacks.

**Constructor:**
```csharp
ButtonTestingScene(Action onBack)
```

---

### SelectBoxTestingScene

Renders an `AtlasSelectBox<string>` with sample items to validate drop-down rendering, item selection, and keyboard navigation.

**Constructor:**
```csharp
SelectBoxTestingScene(Action onBack)
```

---

## Behaviour

1. `MainMenuScene` always shows the Control Testing button (no flag to hide it).
2. `Game1.GoToControlTesting()` creates `ControlTestingScene` and wires `onButtonTesting` → `GoToButtonTesting()`, `onSelectBoxTesting` → `GoToSelectBoxTesting()`, `onBack` → `GoToMainMenu()`.
3. Each sub-scene uses `InitializeMenuScene()` and `ForgeAtlas` for consistent styling.

## Data Model

| Field | Type | Notes |
|---|---|---|
| `_onBack` | `Action` | Returns to previous scene |
| `_onButtonTesting` | `Action` | Launches `ButtonTestingScene` |
| `_onSelectBoxTesting` | `Action` | Launches `SelectBoxTestingScene` |
| `_forgeAtlas` | `SpriteAtlas` | Atlas for button skins |
| `_menuButtons` | `List<AtlasTextButton>` | Cached button refs for uniform sizing |

## Rules & Constraints

- R1: Control Testing is accessible in all build configurations — there is no `#if DEBUG` guard.
- R2: Atlas load failure is non-fatal; scene renders with fallback styles.

## Open Questions

- OQ1: Should Control Testing be hidden in production/release builds? If so, add a compile-time flag or a developer-mode runtime check in `Game1`.

## Cross-References

- [GraphicsEngine/Scenes/Game1](../../GraphicsEngine/Scenes/Game1.md) — `GoToControlTesting()` wires this scene
- [GraphicsEngine/UI/UI.md](../../GraphicsEngine/UI/UI.md) — `AtlasTextButton`, `AtlasSelectBox` controls under test
- [GameFlow/MainMenu](../MainMenu/MainMenu.md) — "Control Testing" button OQ1
