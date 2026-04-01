# UI Subsystem

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview

The UI subsystem provides reusable Nez UI controls and the skin/atlas infrastructure that all game scenes depend on. It sits entirely within `RandomDungeonFighter.GraphicsEngine` and wraps Nez's `Stage`/`UICanvas` primitives with game-specific styling.

## Components

### CustomSkinHelper

Factory for `GameSkin` and Nez UI drawables.

| Method | Purpose |
|---|---|
| `CreateGameSkin(NezContentManager)` | Loads the Cormorant bitmap font and applies it to a new `GameSkin`. Falls back to `CreateDefaultGameSkin()` on load failure. |
| `ConfigureDefaultAtlasButtonStyle(GameSkin, SpriteAtlas)` | Applies 9-slice drawables from the atlas to the skin's default `TextButtonStyle`. Uses sprites `NotClickedButton2`, `ButtonHover2`, `ClickedButton2`. |
| `CreateNinePatch(SpriteAtlas, string, int, int, int, int)` | Thin wrapper over `UIDrawableManager.GetNineSlice`. |
| `CreateDefaultGameSkin()` | Returns a plain `GameSkin` with no custom font (fallback path). |

**Default 9-slice margins:** left=20, right=20, top=15, bottom=15.
**Default button text colour:** `Color(230, 215, 181)`.

---

### UiAtlasManager

Caches `SpriteAtlas` instances by content-path key so scenes do not reload atlases on every navigation. Used by `BaseScene.InitializeMenuScene`.

---

### UIDrawableManager

Low-level helper that creates `NinePatchDrawable` instances from a `SpriteAtlas`. Called by `CustomSkinHelper.CreateNinePatch`.

**Key method:**
```csharp
public static NinePatchDrawable GetNineSlice(SpriteAtlas atlas, string spriteName,
    int left, int right, int top, int bottom)
```

---

### GameSkin

Extends Nez `Skin` with game-specific style registration helpers. Holds the shared `BitmapFont` reference applied to all text-bearing controls.

---

## Reusable Controls

| Control | Nez Base | Purpose |
|---|---|---|
| `AtlasTextButton` | `TextButton` | Button that sources its drawable from a `SpriteAtlas` rather than raw textures. Used throughout menus. |
| `FancyLabel` | `Label` | Label with optional drop-shadow and custom colour. Used for headings and stat readouts. |
| `AtlasSelectBox` | `SelectBox<T>` | Drop-down selector styled with atlas-sourced drawables. |
| `InventoryTableComponent` | `Table` | Scrollable grid that displays an inventory's `ItemInstance` rows. Each row contains an `ImagePanel` and stat labels. |
| `InventoryPopupPanel` | `Container` | Overlay panel shown when an inventory item is selected (shows full item detail + action buttons). |
| `ImagePanel` | `Container` | Fixed-size panel that renders a `Texture2D` (typically output of `ItemRenderer`). |
| `StatusBar` | `ProgressBar` | Coloured progress bar for HP/MP/XP display. |
| `FineSlider` | `Slider` | Slider with a finer visual tick and atlas-sourced track/thumb. Used in Settings scene. |
| `ColumnDefinition` | — | Data class that describes a table column (header text, width, value accessor). Used by `InventoryTableComponent`. |

## Data Model

```
GameSkin (extends Nez Skin)
  └── BitmapFont (Cormorant, loaded via NezContentManager)

UiAtlasManager
  └── Dictionary<string, SpriteAtlas> _cache

UIDrawableManager
  └── (static, no state)

CustomSkinHelper
  └── (static, no state)
```

## Rules & Constraints

- All controls must be constructed after `Nez.Core` is initialised (MonoGame `LoadContent` phase). Constructing them in a constructor is unsafe.
- `UiAtlasManager` cache entries are never evicted during a session; memory footprint is bounded by the number of distinct atlas paths loaded.
- `CustomSkinHelper.CreateGameSkin` never throws; it falls back to the default skin on any exception.
- Controls use the atlas-sourced skin — never raw `Texture2D` references directly.

## Cross-References

- [GraphicsEngine/Scenes/BaseScene](../Scenes/BaseScene.md) — calls `CustomSkinHelper.CreateGameSkin` + `UiAtlasManager`
- [GameFlow scenes](../../GameFlow/README.md) — all menu scenes consume these controls
- [GraphicsEngine/Rendering](Rendering.md) — `ImagePanel` displays output of `ItemRenderer`
