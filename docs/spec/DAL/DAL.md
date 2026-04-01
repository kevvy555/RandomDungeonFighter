# Data Access Layer (DAL)

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview

`RandomDungeonFighter.DAL` provides all persistence for the game. It uses a **dual-tier** storage design:

- **Tier 1 — JsonFile\*Repository:** JSON files stored in `DAL/App_Data/`. Used by `ServiceLayer` services.
- **Tier 2 — DesktopStorageClient / Local\*Store:** JSON files stored in `%AppData%/RandomDungeonFighter/`. Used directly by `Game1` and `CoreGameEngine` (bypasses `ServiceLayer`).

There is no database. The `DbContext` and `UnitOfWork` classes are empty placeholders left for a future database integration that has not been implemented.

**Project target:** `net8.0`

## Tier 1 — JsonFile Repositories

All repositories use `System.Text.Json` with `JsonSerializerDefaults.Web` and `WriteIndented = true`.

| Repository | Interface | File | Notes |
|---|---|---|---|
| `JsonFileCharactersRepository` | `ICharactersRepository` | `DAL/App_Data/characters.json` | SemaphoreSlim(1,1) concurrency gate |
| `JsonFileGameSettingsRepository` | `IGameSettingsRepository` | `DAL/App_Data/settings.json` | Atomic write (write to .tmp → Copy → Delete) |
| `JsonFileRequirementsRepository` | `IRequirementsRepository` | `DAL/App_Data/requirements.json` | `RestoreSeedAsync()` resets to embedded seed data |

**Abstract base:** `Repository<TEntity, TKey>` implements `IRepository<TEntity, TKey>` with `GetByIdAsync` / `GetAllAsync` / `AddAsync` / `UpdateAsync` / `DeleteAsync`. The JSON repositories extend this but override all methods with file-specific implementations.

---

## Tier 2 — DesktopStorageClient & Local Stores

`DesktopStorageClient` is the primary storage used at runtime (by `Game1`, inventory logic, save/load).

**Storage root:** `Environment.GetFolderPath(SpecialFolder.ApplicationData) + "RandomDungeonFighter\"`

| File | Semaphore gate | Contents |
|---|---|---|
| `characters.json` | `_characterGate` | `CharactersDocument` |
| `items.json` | `_itemGate` | `ItemsDocument` |
| `settings.json` | `_settingsGate` | `GameSettings` (DAL model) |
| `dungeon_presets.json` | `_presetsGate` | Dungeon preset configurations |
| `savegame.json` | `_saveGameGate` | Full `SaveGameDocument` |

Each load method returns a new empty document on missing file (no exception). Each save method creates the directory if it does not exist.

**Local\*Store wrappers:**

| Class | Interface | Wraps |
|---|---|---|
| `LocalItemStore` | `IItemStore` | `DesktopStorageClient` (items) |
| `LocalGameSettingsStore` | `IGameSettingsStore` | `DesktopStorageClient` (settings) with in-memory cache |

`LocalGameSettingsStore` caches the loaded `GameSettings` in a private field and serves subsequent reads from cache until `SaveAsync` is called.

---

## Models

### DAL.Models.Characters

```csharp
CharactersDocument { List<Character> Characters }
Character          { Guid Id, string Name }         // minimal — not the CoreGameEngine character
```

> ⚠️ `DAL.Models.Characters.Character` is a minimal persistence model (id + name only). The rich `CoreGameEngine.Models.Character` (stats, inventory, equipment) is a separate class. The two are not shared.

### DAL.Models.Requirements

```csharp
RequirementsDocument { List<SectionNode> Sections }
SectionNode          { string Title, List<RequirementItem> Items }
RequirementItem      { string Id, string Text, RequirementStatus Status, RequirementPriority Priority }
```

### DAL.Models.Settings

```csharp
GameSettings
{
    int    DungeonTileSize          // default: 64
    bool   DungeonFullscreen        // default: false
    float  PlayerSpeedPerSecond     // default: 200
    float  DungeonScrollMargin      // default: 100
    float  DungeonZoomMultiplier    // default: 1.0
}
```

> ⚠️ A second `GameSettings` model exists in `CoreGameEngine.Models` with a different shape. The DAL model and the CoreGameEngine model are **not interchangeable**.

### DAL.Entities

```csharp
BaseEntity<TKey> { TKey Id }  // base for any future EF entities
```

---

## Placeholder / Stub Components

| Component | Status | Detail |
|---|---|---|
| `RandomDungeonFighterDbContext` | Empty placeholder | Extends `DbContext` but declares no `DbSet<>` properties. Never used at runtime. |
| `UnitOfWork` | Stub | `SaveChangesAsync` always returns `0`. `Dispose` is a no-op. |

These exist as scaffolding for a future database integration.

## Data Model Diagram

```
ServiceLayer (Tier 1)
  CharactersService
    └── ICharactersRepository
          └── JsonFileCharactersRepository → DAL/App_Data/characters.json

  GameSettingsService
    └── IGameSettingsRepository
          └── JsonFileGameSettingsRepository → DAL/App_Data/settings.json

  RequirementsService
    └── IRequirementsRepository
          └── JsonFileRequirementsRepository → DAL/App_Data/requirements.json

Game1 / CoreGameEngine (Tier 2)
  DesktopStorageClient
    ├── characters.json   → LocalCharacterStore (not a separate class — used directly)
    ├── items.json        → LocalItemStore : IItemStore
    ├── settings.json     → LocalGameSettingsStore : IGameSettingsStore
    ├── dungeon_presets.json
    └── savegame.json
```

## Rules & Constraints

- Every file operation is guarded by a `SemaphoreSlim(1,1)` per file — safe for concurrent async callers within one process.
- Load methods never throw on missing file — they return empty documents.
- Save methods always recreate the file (`File.Create`, not append).
- The two storage tiers are independent — they write to **different directories** and hold **different data**.

## Known Gaps

| Gap | Detail |
|---|---|
| Dual-tier confusion | Two different `characters.json` / `settings.json` files in different paths. No synchronisation between tiers. |
| `DbContext` is a placeholder | EF integration never implemented |
| `UnitOfWork` is a stub | `SaveChangesAsync` always returns 0 |
| Dual `GameSettings` models | DAL and CoreGameEngine models are separate and must be manually kept in sync |
| No migration path | If file schemas change, there is no migration mechanism |

## Cross-References

- [ServiceLayer](../ServiceLayer/ServiceLayer.md) — consumes Tier 1 repositories
- [GraphicsEngine/Scenes/Game1](../GraphicsEngine/Scenes/Game1.md) — creates `DesktopStorageClient` and `Local*Store` instances (Tier 2)
- [GameFlow/SaveGame](../GameFlow/SaveGame/SaveGame.md) — `savegame.json` is written/read here
- [GameFlow/Settings](../GameFlow/Settings/Settings.md) — settings persistence flow
