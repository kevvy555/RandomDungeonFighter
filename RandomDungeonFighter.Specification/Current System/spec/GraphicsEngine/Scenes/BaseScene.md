# BaseScene

**Status:** In Review
**Last Updated:** 2025-07-14
**Source:** `RandomDungeonFighter.GraphicsEngine/Scenes/BaseScene.cs`

## Overview
Abstract base class for all menu/crafting scenes in the GraphicsEngine. Extends Nez `Scene`. Provides shared font loading, design resolution management, and a `CreateMenuUi` factory used by virtually every scene.

## Core Concepts
- **Font Cache:** Static `Dictionary<string, BitmapFont>` shared across all `BaseScene` instances. Cleared on each call to `InitializeMenuScene()`. Prevents redundant disk loads across scene transitions.
- **DefaultFontPaths:** Six Cormorant fonts pre-loaded by index:
  - [0] `CormorantRegular_22.fnt`
  - [1] `CormorantRegular_28.fnt`
  - [2] `CormorantBold_36.fnt`
  - [3] `CormorantBold_48.fnt`
  - [4] `CormorantBold_72.fnt`
  - [5] `FancyFont.fnt`
- **InitializeMenuScene:** Called in `OnStart()` (or `Initialize()`) by all derived scenes. Sets design resolution to current screen size, sets `ClearColor`, loads fonts if not already loaded.
- **ApplyDesignResolution:** Sets `SceneResolutionPolicy.None` at current `Screen.Width × Screen.Height`. Called from `InitializeMenuScene` and on screen resize.
- **GetDefaultFont(index):** Returns font at `Fonts[index]`. Falls back to `Graphics.Instance.BitmapFont` if the font is null or its texture is disposed.
- **CreateMenuUi:** Factory method that creates a `UICanvas` entity + `Stage`, configures the atlas-backed button style, and returns a `MenuUiContext` struct containing `Canvas`, `Stage`, `Skin`, `ButtonStyle`. Used by most scenes.

## Behaviour
1. `InitializeMenuScene(clearColor?)` → `ApplyDesignResolution()` → `ClearColor = clearColor ?? Black` → if `Fonts.Count == 0`: clear font cache, load all six default fonts.
2. `LoadFont(assetPath)`: checks cache; if present and textures are valid, returns cached. If cache entry is stale (textures disposed), removes and reloads. Returns `null` on failure (non-fatal).
3. `GetDefaultFont(index)`: guard-checks index bounds and texture validity. Falls back to Nez default font.
4. `ApplyDesignResolution()`: always uses current `Screen.Width/Height` with `SceneResolutionPolicy.None`.

## Data Model
| Member | Type | Notes |
|---|---|---|
| `FontCache` | `static Dictionary<string, BitmapFont>` | Shared across all BaseScene instances |
| `Fonts` | `List<BitmapFont>` | Instance list; populated by `InitializeMenuScene` |
| `DefaultFontPaths` | `static string[]` | Six hardcoded font paths (indices 0–5) |

## Rules & Constraints
- R1: `FontCache` is static — fonts persist across scene switches until the next `InitializeMenuScene()` call clears it.
- R2: Font index 4 = `CormorantBold_72` — used by `GameOverScene` for "YOU DIED" heading.
- R3: Font index 1 = `CormorantRegular_28` — used by most scenes as the general-purpose UI font.
- R4: Disposing a scene does not automatically clear `FontCache` — staleness is detected lazily via `Textures[0].IsDisposed`.
- R5: Scenes that inherit `Scene` directly (not `BaseScene`) — `PartLibraryScene`, `PartAuthoringScene`, `SettingsScene` — must manage fonts and resolution themselves.

## Open Questions
- OQ1: `FontCache` is cleared on every `InitializeMenuScene()` call, which means each scene transition reloads all six fonts from disk. This could be optimised to a session-scoped font registry.

## Cross-References
- [GameFlow/MainMenu](../../GameFlow/MainMenu/MainMenu.md) — typical `BaseScene` consumer
- [GraphicsEngine/UI](../UI/UI.md) — `CreateMenuUi` produces the `GameSkin` and atlas button styles
- [GraphicsEngine/Game1](Game1.md) — instantiates all scenes
