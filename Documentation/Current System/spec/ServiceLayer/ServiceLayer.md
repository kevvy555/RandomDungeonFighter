# ServiceLayer

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview

`RandomDungeonFighter.ServiceLayer` is a thin orchestration layer between `Game1` / scene logic and the DAL repositories. Services hold no state of their own — they delegate directly to repository interfaces injected via constructor.

**Project target:** `net8.0`

## Services

### CharactersService / ICharactersService

Wraps `ICharactersRepository`. Used by scenes that need to persist or retrieve the list of player characters.

```csharp
Task<CharactersDocument> GetAsync(CancellationToken ct = default)
Task SaveAsync(CharactersDocument doc, CancellationToken ct = default)
```

`CharactersDocument` — defined in `DAL.Models.Characters`. Contains `List<Character>` where each `Character` holds only `Guid Id` and `string Name` (not the full `CoreGameEngine` character model).

---

### RequirementsService / IRequirementsService

Wraps `IRequirementsRepository`. Returns the seeded requirements tree.

```csharp
Task<RequirementsDocument> GetAsync(CancellationToken ct = default)
```

`RequirementsDocument` is a tree of `SectionNode` → `RequirementItem`. `IRequirementsRepository` additionally exposes `RestoreSeedAsync()` to reset requirements to seed data.

---

### GameSettingsService / IGameSettingsService

Wraps `IGameSettingsRepository`. Used by `SettingsScene` and during startup.

```csharp
Task<GameSettings> GetAsync(CancellationToken ct = default)
Task SaveAsync(GameSettings settings, CancellationToken ct = default)
```

> ⚠️ **Model discrepancy:** `GameSettings` here refers to `DAL.Models.Settings.GameSettings` (dungeon tile size, fullscreen, player speed, scroll margin, zoom). A separate `CoreGameEngine.Models.GameSettings` also exists. These are distinct models; the service layer and DAL operate on the DAL model only.

---

### DungeonService / IDungeonService

**Status: Hollow placeholder.** Both the interface and implementation are empty. No methods defined.

> ⚠️ **Gap:** `IDungeonService` / `DungeonService` are stubs with no behaviour. Dungeon-related persistence or logic has not yet been designed at the service layer.

---

## Supporting Types

### IMapper\<TSource, TDestination\>

Defined in `ServiceLayer.Abstractions.Mapping`. Generic mapping interface.

```csharp
TDestination Map(TSource source);
```

> ⚠️ **Gap:** No implementations of `IMapper<,>` are present in the codebase. The interface exists but is unused.

---

### ServiceException

Inherits from `System.Exception`. Three-constructor pattern (message, message+innerException, serialization). Acts as the base exception type for all service-layer failures. Currently not thrown by any service (thin services propagate repository exceptions directly).

## Data Model

```
ServiceLayer
  ├── Services/
  │   ├── CharactersService     : ICharactersService
  │   ├── RequirementsService   : IRequirementsService
  │   ├── GameSettingsService   : IGameSettingsService
  │   └── DungeonService        : IDungeonService  ← hollow
  ├── Abstractions/
  │   ├── Services/             (4 interfaces)
  │   └── Mapping/IMapper<,>    ← unimplemented
  └── Exceptions/
      └── ServiceException
```

## Rules & Constraints

- Services are stateless — no caching or in-memory state.
- All methods are async (`Task`-returning) even when the underlying repository may be synchronous.
- `ServiceException` should be used to wrap unexpected repository errors, but this is not enforced in the current implementation.

## Known Gaps

| Gap | Detail |
|---|---|
| `IDungeonService` is hollow | No dungeon-related service methods designed yet |
| `IMapper<,>` has no implementations | Interface defined, never used |
| `ServiceException` never thrown | Services propagate raw exceptions from repositories |
| No DI registration | Services are manually instantiated in `Game1` |

## Cross-References

- [DAL](../DAL/DAL.md) — repository interfaces and implementations consumed by these services
- [GraphicsEngine/Scenes/Game1](../GraphicsEngine/Scenes/Game1.md) — creates and owns all service instances
- [GameFlow/Settings](../GameFlow/Settings/Settings.md) — `GameSettingsService` consumer
- [GameFlow/CharacterSelection](../GameFlow/CharacterSelection/CharacterSelection.md) — `CharactersService` consumer
