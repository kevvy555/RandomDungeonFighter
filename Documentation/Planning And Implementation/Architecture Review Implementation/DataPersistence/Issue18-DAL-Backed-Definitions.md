# Issue 18 — DAL-Backed Definitions

**Severity:** Medium  
**Refactor stage:** 3  
**Depends on:** DAL repositories stable, Issue Host (Game1 wiring)  
**Related:** Project rules 15–18, Issue 08 (sprite paths in defs)

---

## 1. Deep dive — current architecture

### Production host path

[Game1.cs](../../../../RandomDungeonFighter.GraphicsEngine/Game1.cs):

```csharp
_partService = new StubPartDefinitionService();
var seedDoc = GameDataSeeder.CreateSeedDocument();
```

Stub services (~900 lines each) embed catalogs in C#.

### Other in-Core content

| Source | Lines (approx) |
|--------|----------------|
| `GameDataSeeder` | ~1,998 |
| `DefaultWeaponCatalog` | static weapon entries |
| `InitialSpeciesData` | ~1,007 |
| `ItemPartFlatSpritePathResolver` | path strings |

### DAL role today

JSON stores, `DesktopStorageClient`, character/item/settings — definitions **can** persist via `GameDefinitionsDocument` but host still seeds from code.

---

## 2. Problem analysis

**Why it matters**

- Violates authoritative-data-over-hardcoded-maps rule.
- Content authors cannot extend materials/parts without recompile.
- Graphics and Core duplicate presentation paths.

**Future failure modes**

- Mod support blocked
- Merge conflicts on giant seed files
- Inconsistent part ids between stub and save file

---

## 3. Target design

### Single loader (DAL)

- JSON under user data or shipped `Content/Definitions/` (DAL path policy).
- `IDefinitionStore` implementation reads from `IGameDefinitionsRepository` — **not** stub in production.

### Stubs scope

`StubPartDefinitionService` / `StubMaterialDefinitionService` → **test projects only**.

### Definition model extensions

Add presentation fields to `PartDef` / `MaterialDef`:

- `SpriteRef` or logical swatch id (engine-agnostic)
- Optional `FlatSpritePath` if still required for MonoGame until registry pattern complete

Delete `ItemPartFlatSpritePathResolver` static maps when migrated.

### Migration strategy

1. Export `GameDataSeeder.CreateSeedDocument()` to JSON files in repo (one-time tool).
2. Load JSON on startup; hash verify against embedded manifest optional.
3. Incremental: materials first, then parts, then species/weapons.

---

## 4. Implementation plan

1. Audit `GameDefinitionsDocument` schema vs seeder output — align fields.
2. Add DAL loader `JsonDefinitionStore : IDefinitionStore`.
3. Change `Game1` to load from `DesktopStorageClient` definitions path; fallback seed only if missing (first run).
4. Move species/weapon catalogs to JSON or dedicated definition collections.
5. Remove unused stub registrations from production `#if DEBUG` optional.
6. Update Graphics `ItemRenderer` / `ItemVisualCacheService` to read def presentation fields.
7. Delete or shrink `GameDataSeeder` to test fixture builder only.

### Tests

- DAL round-trip: load JSON → resolve part by id
- Graphics smoke: item still renders correct sprite

---

## 5. Acceptance criteria

- [ ] Production host does not instantiate `StubPartDefinitionService`.
- [ ] New part can be added via JSON only (documented workflow).
- [ ] Static id→path maps in Core reduced to zero or documented temporary exceptions per rule 18.

---

## 6. Risks

**Change size:** Large | **Risk:** Medium — content migration errors
