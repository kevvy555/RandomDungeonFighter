# Persistence

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview

The `CoreGameEngine.Items.Persistence` namespace handles **serialisation and deserialisation** of all game-state objects to and from JSON on disk. It follows a strict DTO pattern: domain objects are mapped to flat, versioned data-transfer objects, serialised with `System.Text.Json`, and written atomically via `AtomicFileWriter` to prevent file corruption on crash. Runtime-only state (stress, magic flow) is **never persisted**.

## Serialisation Format

All files use `System.Text.Json` with the following shared options:

| Option | Value |
|---|---|
| `WriteIndented` | `true` (human-readable) |
| `AllowTrailingCommas` | `true` |
| `ReadCommentHandling` | `Skip` |
| `DefaultIgnoreCondition` | `WhenWritingNull` |
| `PropertyNamingPolicy` | `camelCase` (GameDefinitionsStorage only) |
| `JsonStringEnumConverter` | `camelCase` (GameDefinitionsStorage only) |

All writes go through `AtomicFileWriter.WriteAllTextAtomic` — writes to a temp file then renames to avoid partial-write corruption.

---

## Components

### ItemSerializer

Converts `ItemInstance` ↔ `ItemInstanceDto`. Used by character save/load to persist equipped and inventory items.

```csharp
public sealed class ItemSerializer : IItemSerializer
{
    public ItemInstanceDto ToDto(ItemInstance item);
    public ItemInstance FromDto(ItemInstanceDto dto);
}
```

**Serialisation rules:**
- Parts are ordered by `PartId` for deterministic output.
- Connections are ordered by `(AnchorKind, ParentPartId, ChildPartId, AnchorSlotId)`.
- `LifecycleState` is serialised as its enum name string.
- **Runtime-only state is intentionally not loaded** — `StressState` and `MagicState` are reset to defaults on deserialisation.
- `SchemaVersion` and `DefinitionVersion` are carried through to support future migrations.

---

### PartLibraryStorage

Loads and saves the player's **authored part library** (the pool of custom part definitions for item assembly).

```csharp
public sealed class PartLibraryStorage
{
    public string FilePath { get; }
    public IReadOnlyList<PartAuthoringDefinition> Load();
    public void Save(IReadOnlyList<PartAuthoringDefinition> parts);
    public static string GetDefaultPath();  // <BaseDirectory>/part-library.json
}
```

**Default path:** `<AppContext.BaseDirectory>/part-library.json`

**Load behaviour:** Returns empty list if file does not exist (safe first-run default).

---

### GameDefinitionsStorage

Loads and saves the `GameDefinitionsDocument` — the master game data document (item definitions, material definitions, etc.).

```csharp
public sealed class GameDefinitionsStorage
{
    public GameDefinitionsDocument Load();
    public void Save(GameDefinitionsDocument doc);
    public static string GetDefaultPath();
    // → %AppData%/RandomDungeonFighter/definitions.json
}
```

**Default path:** `%AppData%/RandomDungeonFighter/definitions.json`

**Load behaviour:** Returns a default `GameDefinitionsDocument` if file does not exist.

**Note:** Uses `camelCase` property naming and `JsonStringEnumConverter` — format differs from other storage classes.

---

## DTOs

### ItemInstanceDto / PartDto / ConnectionDto

Complete item graph serialisation.

```
ItemInstanceDto
  ├── SchemaVersion     string  (int version as string)
  ├── DefinitionVersion string
  ├── ItemId            string  (Guid "D" format)
  ├── RootPartId        string
  ├── LifecycleState    string  (enum name: Draft | Active | Broken)
  ├── OwnerCharacterId  string? (nullable)
  ├── Tags              List<string>
  ├── Parts             List<PartDto>
  │     ├── PartId, DefinitionId, MaterialId   string
  │     ├── MQ, AQ                             int  (manufacturing/assembly quality)
  │     ├── Transform   { X, Y, RotationDeg, ScaleX=1.0, ScaleY=1.0 }
  │     ├── Durability  { Current01 }           double (0.0–1.0)
  │     └── Instability { Current }             int
  └── Connections       List<ConnectionDto>
        ├── ParentPartId, ChildPartId   string
        ├── AnchorKind                  string  (enum name)
        └── AnchorSlotId               string?
```

> **Not persisted:** `StressState` (accumulated joint stress), `MagicState` (instability level, IsMagicDependent). Both are recomputed at runtime.

---

### CharacterDto

Full character snapshot.

```
CharacterDto
  ├── SchemaVersion, DefinitionVersion
  ├── CharacterId, Name                  string
  ├── Race, Class, Kind                  int (enum)
  ├── BaseDamage, IsDead                 float / bool
  ├── Health, MaxHealth, HealthRegenPerSecond
  ├── BodyMaterialId                     string
  ├── VisionRange, VisionArcDegrees      float
  ├── Attributes  { Strength, MagicalAttribute }
  ├── Crafting    { Skills: Dict<string,double>, Aptitudes: { Physical, Precision, Arcane } }
  ├── Lifeforce   { Current, Max, RegenPerSecond, IsExhausted, ExhaustionCooldownSecondsRemaining }
  ├── Stamina     { Current, Max, … }
  ├── CurrentCarryMass, MaxCarryMass
  ├── Stats       Dict<string,double>  → keys: Strength, Dexterity, Intelligence, CraftingSkill
  ├── Inventory   { ItemIds: List<string>, Materials: List<MaterialStackDto> }
  └── Equipped    { slot → ItemId mappings }
```

**`MaterialStackDto`**: `{ MaterialId, MQ, Quantity, Yield }`

---

### SessionDto

Lightweight session manifest — references by id only (items and characters are stored separately).

```csharp
public sealed class SessionDto
{
    public int SchemaVersion { get; set; }
    public string DefinitionVersion { get; set; }
    public string SessionId { get; set; }
    public long Tick { get; set; }
    public List<string> CharacterIds { get; set; }
    public List<string> ItemIds { get; set; }
}
```

**Domain type:** `Items.Persistence.SessionState` — maps to/from `SessionDto` via `DtoMapping`.

---

### PartLibraryDto / PartDefinitionDto / AnchorDefinitionDto

Serialisation of custom part definitions.

```
PartLibraryDto
  ├── Version    int  (default 1)
  └── Parts      List<PartDefinitionDto>
        ├── Id, DisplayName, Category        string
        ├── DefaultWidth, DefaultHeight      double
        ├── SpriteAssetPath                  string?
        ├── AllowedMaterialCategories        List<string>? (enum names)
        └── Anchors                          List<AnchorDefinitionDto>
              ├── AnchorSlotId, Kind         string
              ├── NormalizedX, NormalizedY   double (0.0–1.0 in part-local space)
              ├── AllowsMultipleChildren     bool
              ├── MaxChildren                int
              ├── SnapRotationDeg, SnapRadiusLocal  double
              ├── Label                      string?
              └── ChildLocalSnapX/Y          double?
```

---

## DtoMapping (static partial class)

Extension methods in `Items.Persistence.Mapping`. Three partial files composing a single `DtoMapping` static class:

| File | Methods |
|---|---|
| `DtoMapping_Character.cs` | `Character.ToDto()`, `CharacterDto.ToDomain(defs)` |
| `DtoMapping_Item.cs` | `ItemInstance.ToDto()`, `ItemDto.ToDomain()`, `PartInstance.ToDto()`, `ConnectionInstance.ToDto()` |
| `DtoMapping_Session.cs` | `SessionState.ToDto()`, `SessionDto.ToDomain()` |

**Character mapping stats fields:**

| DTO key | Domain property |
|---|---|
| `"Strength"` | `c.Strength` |
| `"Dexterity"` | `c.Dexterity` |
| `"Intelligence"` | `c.Intelligence` |
| `"CraftingSkill"` | `c.CraftingSkill` |

---

## File Locations

| Storage class | Default path |
|---|---|
| `PartLibraryStorage` | `<AppContext.BaseDirectory>/part-library.json` |
| `GameDefinitionsStorage` | `%AppData%/RandomDungeonFighter/definitions.json` |
| `ItemSerializer` | No fixed path — serialises to DTO in memory; caller writes to disk |

> `DungeonGenerationPreset` is persisted separately via `DesktopStorageClient` (in the Desktop project), not through these classes.

---

## Rules & Constraints

- R1: `StressState` and `MagicState` are runtime-only — **never written to disk, always reset on load**.
- R2: All writes use `AtomicFileWriter.WriteAllTextAtomic` to prevent partial-write corruption.
- R3: `SchemaVersion` and `DefinitionVersion` are included in all DTOs to support future migration.
- R4: Parts and connections are sorted deterministically before serialisation to produce stable diffs.
- R5: `ItemSerializer.FromDto` uses ordered deserialisation — parts then connections, both sorted.
- R6: `PartLibraryStorage.Load()` returns an empty list (not null/error) when file is missing.
- R7: `GameDefinitionsStorage` uses `camelCase` naming and enum-as-string — format incompatible with other storage classes.

## Known Gaps

| Gap | Detail |
|---|---|
| No versioned migration pipeline | `SchemaVersion` is stored but no `Migrate(v1→v2)` logic found |
| `CharacterDto.Equipped` format | Slot→ItemId mapping structure not fully read |
| `ItemSerializer` vs `DtoMapping_Item` | Two parallel conversion paths exist — usage context unclear |
| Session persistence trigger | `SessionDto` saves a manifest but no code found that orchestrates a full save-on-checkpoint |
| `AtomicFileWriter` implementation | Not read — temp-file rename assumed but not verified |

## Cross-References

- [CoreGameEngine/Simulation](../Simulation/Simulation.md) — `StressState`/`MagicState` are runtime-only; excluded from persistence
- [CoreGameEngine/Items](../Items/Items.md) — `ItemInstance`, `PartInstance`, domain model being serialised
- [CoreGameEngine/Gameplay](../Gameplay/Gameplay.md) — `DungeonGenerationPreset` saved separately via `DesktopStorageClient`
- [DAL](../../DAL/DAL.md) — `DesktopStorageClient` used for presets and character saves at desktop layer
- [GameFlow/PartAuthoring](../../GameFlow/PartAuthoring/PartAuthoring.md) — `PartLibraryStorage` loaded/saved by part authoring scene
