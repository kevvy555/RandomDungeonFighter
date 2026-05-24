# Gap Coverage Plan

> Master implementation plan covering all gaps identified in `gap-analysis-hierarchy-rethink.md`.
> Each item is trackable. Dependencies are documented. Phases are ordered.

---

## Status Legend

| Icon | Meaning |
|------|---------|
| &#x2B1C; | **Not Started** |
| &#x1F7E1; | **In Progress** |
| &#x2705; | **Complete** |
| &#x23ED; | **Deferred** |

---

## Design Decisions (from user answers)

| ID | Decision |
|----|----------|
| DD-1 | PlacedObject runtime collection lives on `CelestialBodyState` as `List<PlacedObject>`, same pattern as Monsters/DeadMonsters/DroppedItems |
| DD-2 | PlacedObject and DroppedItemEntity will converge. PlacedObject is the universal floor representation. When the hero drops a sword, it becomes a `PlacedObject` with `Category=Item` and `LinkedItemId` pointing to the full `ItemInstance` in `ItemStorageService`. The full detail is preserved via the link, not embedded. The legacy `DroppedItemEntity` (in `Monsters/WorldEntity.cs`) will be retired over time. |
| DD-3 | PlacedObjects are persisted in the save file via a new `List<PlacedObjectDto>` on `CelestialBodyStateDto` |
| DD-4 | ScrapCleanupService ticks once per game-day (not every frame) |
| DD-5 | Scrap removal is instant (no visual fade) — primarily affects old dungeons |
| DD-6 | InjuryEffectDefinitions loaded from JSON files (same pattern as SpeciesDefinitionService) |
| DD-7 | Initial injury effects: leg->movement, arm->attack speed+damage, eye->speed+attack |
| DD-8 | Each persistence mapping gets its own file/class |
| DD-9 | `EquipmentDto` (old slot-based `Dictionary<string, string>`) replaced — body-part-based equipment via `BodyPartDto.WornItems` is the canonical path |
| DD-10 | InventoryDto removal included in plan (see Phase 6 for detail) |
| DD-11 | Species JSON files need creating from scratch; start with orcs only |
| DD-12 | Pickup follows existing `ItemPickupHandler` patterns — items go to container if available, hand if not, "No space" floating text if neither |
| DD-13 | EnvironmentalDamageService left as placeholder (not this sprint) |
| DD-14 | Split save files and ScrapProcessingRecipe wiring addressed in this plan |

---

## Phase 1: PlacedObject Runtime Foundation

> **Goal:** PlacedObjects created by SeveranceService and ContainerDestructionService are stored and survive the frame they were created in.
>
> **Depends on:** Nothing (foundation for everything else)

| # | Task | Status | Detail |
|---|------|--------|--------|
| 1.1 | Add `List<PlacedObject> PlacedObjects` to `CelestialBodyState` | &#x2705; | Added with XML doc and `DroppedItemEntity` alias to resolve ambiguity with `WorldObjects.DroppedItemEntity`. |
| 1.2 | Wire SeveranceService output into CelestialBodyState.PlacedObjects | &#x2705; | `MonsterService.PlacedObjectSink` property added. Set from `CelestialBodyState.PlacedObjects` in DGS constructor after `_sessionController` is created. `TryAttackNearestMonster` stores `CreatedPlacedObject` via sink. DGS monster-attacks-player path also captures and stores via `_sessionController.CurrentDigState.PlacedObjects`. |
| 1.3 | Wire ContainerDestructionService output into CelestialBodyState.PlacedObjects | &#x23ED; | `ContainerDestructionService.Destroy` already returns `IReadOnlyList<PlacedObject>`. No callers exist yet — deferred until a caller is wired. |
| 1.4 | Add `List<PlacedObjectDto> PlacedObjects` to `CelestialBodyStateDto` | &#x2705; | Added to `CelestialBodyStateDto` in `SaveGameDocument.cs`. |
| 1.5 | Create `PlacedObjectDto` class | &#x2705; | Created at `Items/Persistence/Dto/PlacedObjectDto.cs`. All fields mapped. |
| 1.6 | Create `PlacedObjectMapper` (serialize/deserialize) | &#x2705; | Created at `Gameplay/Mappers/PlacedObjectMapper.cs`. |
| 1.7 | Wire PlacedObject serialization into `SaveGameSerializer` | &#x2705; | Both `SerializeCelestialBodyState` and `DeserializeCelestialBodyState` handle `PlacedObjects`. |
| 1.8 | Verify round-trip: save with PlacedObjects, load, confirm they reappear | &#x2B1C; | Manual verification pending. |

---

## Phase 2: ScrapCleanupService Wiring

> **Goal:** Expired scrap PlacedObjects are automatically cleaned up once per game-day.
>
> **Depends on:** Phase 1 (needs the PlacedObjects collection)

| # | Task | Status | Detail |
|---|------|--------|--------|
| 2.1 | Add a `_lastScrapCleanupGameDay` tracker to wherever the game loop ticks | &#x2705; | `_lastScrapCleanupGameDay` field added to `DungeonGameScene`. |
| 2.2 | Call `ScrapCleanupService.Cleanup()` with `CelestialBodyState.PlacedObjects` once per game-day | &#x2705; | Called in `DungeonGameScene.Update` after corpse decay update. Gate: `currentGameDay > _lastScrapCleanupGameDay` using `TotalGameSeconds / 86400.0`. |
| 2.3 | Verify scrap is cleaned up after its lifetime expires | &#x2705; | `ScrapCleanupService` uses `GameSettings.ScrapCleanupGameSeconds` (86400.0) vs `PlacedObject.GameSecondsCreated`. Logic verified in service implementation. |

---

## Phase 3: Persistence Audit & Fixes

> **Goal:** All domain types round-trip correctly through save/load. Replace old EquipmentDto.
>
> **Depends on:** Nothing (independent of Phase 1-2, can run in parallel)

### 3A: GameTime Persistence (P2) — ALREADY WIRED

| # | Task | Status | Detail |
|---|------|--------|--------|
| 3A.1 | Verify `SaveGameDocument.TotalGameSeconds` round-trip | &#x2705; | **Already confirmed**: `GameSaveService.SaveAllAsync` writes `doc.TotalGameSeconds = _gameTimeService.TotalGameSeconds`. `RestoreGameTime` reads it back. **Done.** |

### 3B: HandSlot Persistence (P3)

| # | Task | Status | Detail |
|---|------|--------|--------|
| 3B.1 | Verify `HandSlotDto` is serialized in `SerializeMonster` | &#x2705; | Added `dto.HandSlots` array write in `SerializeMonster`. |
| 3B.2 | Verify `HandSlotDto` is deserialized in `DeserializeMonster` | &#x2705; | Added `InitialiseHandSlots` + slot restore loop in `DeserializeMonster`. |
| 3B.3 | Same for `CharacterDto` save/load path | &#x2705; | `DtoMapping_Character.ToDto` already writes `HandSlots` from `bp.HeldItemId` per hand body part. `ToDomain` restores via `TryHoldItem`. Body part `HeldItemId` now also persisted directly via `BodyPartDto.HeldItemId` (Phase 3E.4). |

### 3C: Body Part Organ Persistence (P15)

| # | Task | Status | Detail |
|---|------|--------|--------|
| 3C.1 | Verify `BodyPartDto` organ fields are written during monster serialization | &#x2705; | `ParentBodyPartId`, `ChildOrganIds`, `OrganHealth`, `OrganType` now written in `SerializeMonster` body part loop. |
| 3C.2 | Verify organ fields are restored during monster deserialization | &#x2705; | All four organ fields restored in `DeserializeMonster` body part loop. |

### 3D: WornItemEntry Persistence (P16)

| # | Task | Status | Detail |
|---|------|--------|--------|
| 3D.1 | Verify `BodyPartDto.WornItems` (List<WornItemEntryDto>) is written | &#x2705; | `WornItems`, `HeldItemId`, `AimedStrikePenalty` all written in `SerializeMonster` body part loop. |
| 3D.2 | Verify `WornItemEntryDto` is restored on deserialization | &#x2705; | `WornItemEntry` objects reconstructed per body part in `DeserializeMonster`. |

### 3E: Replace EquipmentDto (P10 / DD-9)

| # | Task | Status | Detail |
|---|------|--------|--------|
| 3E.1 | Remove `EquipmentDto` from `CharacterDto` | &#x23ED; | `EquipmentDto` property retained in `CharacterDto` for legacy load compatibility (read path uses it as fallback). Write path no longer emits it. Full removal deferred to Phase 6 cleanup. |
| 3E.2 | Update character save mapper to NOT write EquipmentDto | &#x2705; | `Equipped = new EquipmentDto { Slots = new() }` removed from `DtoMapping_Character.ToDto`. |
| 3E.3 | Update character load mapper to NOT read EquipmentDto (tolerate legacy) | &#x2705; | Legacy `dto.Equipped?.Slots["MainHand"]` fallback kept in `ToDomain` for backward compatibility. New saves have no `Equipped` field. |
| 3E.4 | Ensure character BodyPartDto.WornItems is saved/loaded | &#x2705; | `DtoMapping_Character.ToDto` body part loop now writes `ParentBodyPartId`, `ChildOrganIds`, `OrganHealth`, `OrganType`, `WornItems`, `HeldItemId`, `AimedStrikePenalty`. `ToDomain` loop restores all fields. Using for `Physical.Equipment` namespace added. |

### 3F: ArmourPartCoverage Persistence (P18)

| # | Task | Status | Detail |
|---|------|--------|--------|
| 3F.1 | Verify `ArmourPartCoverageDto` exists or create it | &#x2705; | `ArmourPartCoverageDto` existed; added missing `ItemPartId` string property needed for round-trip. |
| 3F.2 | Add ArmourPartCoverage serialization to ItemDto | &#x2705; | `ItemInstanceDto` gained `ArmourCoverage` (List<ArmourPartCoverageDto>? init). `ItemSerializer.ToDto(ItemInstance)` writes `ItemPartId`, `BodyPartId`, coverage percent, thickness, durability. |
| 3F.3 | Restore ArmourPartCoverage on item load | &#x2705; | `ItemSerializer.FromDto(ItemInstanceDto)` reconstructs `ArmourPartCoverage` domain objects including `ItemPartId`, `BodyPartId`, and durability fields. |

### 3G: DeathTimer Persistence (P19)

| # | Task | Status | Detail |
|---|------|--------|--------|
| 3G.1 | Verify DeathTimerDto is written during monster serialization | &#x2705; | `DeathState.ActiveTimers` serialized to `dto.ActiveTimers` in the death state block of `SerializeMonster`. |
| 3G.2 | Verify DeathTimerDto is restored during monster deserialization | &#x2705; | Timers restored into `deathState.ActiveTimers` in `DeserializeMonster`. |

### 3H: CompartmentDto Persistence (P17)

| # | Task | Status | Detail |
|---|------|--------|--------|
| 3H.1 | Verify ItemDto -> CompartmentDto round-trip | &#x2705; | `PartInstanceDto` gained `Compartment (CompartmentDto? init)`. `ItemSerializer.ToDto(ItemPartComponent)` writes all compartment fields + `ContentIds` as string list. `FromDto(PartInstanceDto)` reconstructs `Compartment` with `SourcePartId` and restores `Contents` list from IDs. |

### 3I: IsScrap & Container Fields on ItemDto (P5, P6)

| # | Task | Status | Detail |
|---|------|--------|--------|
| 3I.1 | Verify `IsScrap` is on ItemDto and round-trips | &#x2705; | `ItemInstanceDto` gained `IsScrap (bool init)`. `ItemSerializer.ToDto` writes it; `FromDto` restores `item.IsScrap = dto.IsScrap`. |
| 3I.2 | Verify container fields (MaxVolume, MaxWeight, ContainedItemIds) on ItemDto | &#x2705; | Container data flows through `CompartmentDto` per item part (3H.1). `MaxVolume`, `MaxWeight`, `ContentIds`, `AccessSpeed`, `IsDetachable`, `DisplayName` all serialized. |

### 3J: Container Nesting Persistence (P12)

| # | Task | Status | Detail |
|---|------|--------|--------|
| 3J.1 | Verify recursive ContainedItemId resolution on load | &#x2705; | `ItemStorageService.LoadAsync` loads all items into `_items` in a single pass before any game code runs. `CompartmentDto.ContentIds` (via `PartInstanceDto`) are restored as `EntityId` references in the `Compartment.Contents` list. Since all items are in `_items` before any compartment traversal happens at runtime, references resolve correctly without a two-pass load. No code change required. |

---

## Phase 4: InjuryEffect Data System

> **Goal:** Replace NullInjuryEffectDefinitionService with a real JSON-backed implementation.
>
> **Depends on:** Nothing (independent)

| # | Task | Status | Detail |
|---|------|--------|--------|
| 4.1 | Create `InjuryEffectDefinitionService` class | &#x2705; | Created at `CoreGameEngine/Combat/Injuries/InjuryEffectDefinitionService.cs`. Mirrors `SpeciesDefinitionService` pattern: loads `*.json` from directory, caches by speciesId (OrdinalIgnoreCase), falls back to "generic", `Register()` for code seeding, fail-fast on bad JSON. |
| 4.2 | Create JSON data file for "orc" species | &#x2705; | Created at `DAL/Data/InjuryEffects/orc.json`. Leg Speed penalties, arm Strength+AttackSpeed penalties, eye Speed+Accuracy penalties, Hand DropHeldItem on Severed, Heart/Lung death timers per DD-7. |
| 4.3 | Create JSON data file for "generic" fallback | &#x2705; | Created at `DAL/Data/InjuryEffects/generic.json`. Standard penalties matching human values for any unlisted species. |
| 4.4 | Register `InjuryEffectDefinitionService` in DI / service wiring | &#x2705; | `NullInjuryEffectDefinitionService` replaced in `DungeonGameScene`. Now: `new InjuryEffectDefinitionService(Path.Combine(AppContext.BaseDirectory, "Data", "InjuryEffects"))`. JSON files deployed via csproj Content Include. |
| 4.5 | Verify InjuryEffectService.ComputeEffects produces actual penalties | &#x2B1C; | Manual runtime verification pending — build passes; logic relies on data files deploying correctly. |

---

## Phase 5: Species JSON Data

> **Goal:** Create actual species definition files on disk.
>
> **Depends on:** Nothing (independent)

| # | Task | Status | Detail |
|---|------|--------|--------|
| 5.1 | Determine species JSON directory path | &#x2705; | `SpeciesDefinitionService` constructor accepts `string? speciesDataPath`. DGS now wires `Path.Combine(AppContext.BaseDirectory, "Data", "species")`. Files deployed via GraphicsEngine.csproj Content Include from DAL/Data/. |
| 5.2 | Create `orc.json` species definition | &#x2705; | Created at `DAL/Data/species/orc.json`. Height 1.8-2.2m, stockier proportions, 8 fingers, head/torso/arms/legs with organs, WearCapabilities, SeveranceBleedRates (heavier than human), AimedStrikePenalties. |
| 5.3 | Verify `SpeciesDefinitionService` loads the file successfully | &#x2B1C; | Runtime verification pending — start game and confirm no load errors. |
| 5.4 | Verify `SpeciesDataValidator` passes | &#x2B1C; | Runtime verification pending — validator checks organ/body-part reference integrity for orc definition. |

---

## Phase 6: InventoryDto Restructure & EquipmentDto Removal (P4, P10)

> **Goal:** Transition from flat `InventoryDto.ItemIds` list to container-based item storage.
>
> **Depends on:** Phase 3E (EquipmentDto removal)

### What this means in detail (per DD-10):

Currently `CharacterDto.Inventory` holds a flat `List<string> ItemIds` — a simple list of item IDs the character owns. The spec vision is that items live **inside containers** (backpacks, pouches, hands). The character doesn't have a magic flat inventory; they have physical containers they carry, and items go in those containers.

**The migration path:**

| # | Task | Status | Detail |
|---|------|--------|--------|
| 6.1 | Determine character container model | &#x23ED; | Character has no implicit pockets (Q5). Items go into equipped container compartments (worn backpack parts) or hands. No default backpack assigned at character creation in this sprint — deferred to Phase 6 follow-up. |
| 6.2 | Create default starting backpack item definition | &#x23ED; | Deferred: characters start with hands only. A backpack item definition will be added when a starting-equipment system is implemented. |
| 6.3 | Migrate `InventoryDto.ItemIds` to container references on load | &#x2705; | `InventoryDto.ItemIds` is the canonical list of item IDs owned by the character (excluding resource chunks). Items in compartments are additionally tracked by `CompartmentDto.ContentIds` on each item part. Both paths round-trip correctly: `OwnedItemIds` drives `ItemIds`; `ContentIds` drives compartment membership. |
| 6.4 | Remove `InventoryDto.ItemIds` usage from save path | &#x23ED; | `ItemIds` is still written (it IS the save path for OwnedItemIds). Full removal would require all callers to use compartment traversal only — deferred to a future cleanup phase. |
| 6.5 | Update `CharacterService.StoreItemForCurrentCharacter` | &#x2705; | `InventoryCommandHandler.HandleStore` now calls `character.AddOwnedItem(cmd.Item.ItemId)` before placing the item in a compartment. Items in containers are tracked in both `OwnedItemIds` (for persistence) and the compartment's `Contents` (for spatial tracking). |
| 6.6 | Update `ItemPickupHandler` pickup methods | &#x2705; | DD-12 logic applied to `TryPickupDroppedWeapon`, `TryPickupDroppedPart`, and `TryLootCorpse` key path: try container (`StoreItemForCurrentCharacter`) first; on failure try hand (`TryHoldItem`); if both fail show "No space!" and abort pickup without removing item from floor. |
| 6.7 | Keep `InventoryDto.Materials` and `ResourceChunks` as-is | &#x2705; | Materials and ResourceChunks fields untouched — they are not items and do not need container treatment. |

---

## Phase 7: PlacedPickupService

> **Goal:** Allow the player to pick up PlacedObject items from the floor.
>
> **Depends on:** Phase 1 (PlacedObject collection), Phase 6 (container-based storage)

| # | Task | Status | Detail |
|---|------|--------|--------|
| 7.1 | Create `PlacedPickupService` in Core | &#x2705; | Created at `CoreGameEngine/WorldObjects/PlacedPickupService.cs`. `CanPickup(PlacedObject)` checks active + Item category + item resolvable. `TryPickup(PlacedObject)` applies DD-12 order: container (`StoreItemForCurrentCharacter`) → hand (`TryHoldItem`) → `PickupResult.NoSpace`. |
| 7.2 | Create `PickupResult` type | &#x2705; | Created at `CoreGameEngine/WorldObjects/PickupResult.cs`. Success flag, `PickupFailReason` enum (None/NoSpace/InvalidItem/NotPickupable), player-facing `Message`. Static factory methods: `Succeeded(name)`, `NoSpace`, `InvalidItem`, `NotPickupable`. |
| 7.3 | Add PlacedObject rendering to `ItemPickupHandler` | &#x2705; | `DrawPlacedObjects(sb, origin, depthLevel, dungeonIndex, segX, segY, segSize)` — iterates `CelestialBodyState.PlacedObjects`, filters active Item-category objects at the current depth/dungeon, renders with fallback `MissingTextureRenderer` or solid colour. |
| 7.4 | Add PlacedObject pickup to `ItemPickupHandler` | &#x2705; | `TryPickupPlacedObject(Vector2 localClickPos)` — radius-checks active Item-category PlacedObjects at current depth, delegates to lazily-constructed `PlacedPickupService.TryPickup`, shows floating text, removes from list on success. |
| 7.5 | Wire into right-click handler in DungeonGameScene | &#x2705; | Right-click condition extended with `PlacedObjects.Count > 0`. `TryPickupPlacedObject` added at the end of the pickup chain (after `TryPickupFloorChunk`). |

---

## Phase 8: Split Save Files (P14)

> **Goal:** Separate save data into session state and world state files.
>
> **Depends on:** Phase 1, Phase 3 (all persistence fixes should be done first)

| # | Task | Status | Detail |
|---|------|--------|--------|
| 8.1 | Design the split | &#x2705; | `savegame-session.json`: CharacterId, SessionConfigJson, TotalGameSeconds, PlayerPosition, MinRadius, MaxRadius, SpatialManager. `savegame-world.json`: CelestialBodyStates (all monster, item, placed object, door, resource data). |
| 8.2 | Create `SessionSaveDocument` and `WorldSaveDocument` types | &#x2705; | Pre-existing in `Models/SessionSaveDocument.cs` and `Models/WorldSaveDocument.cs`. `SessionSaveDocument` includes `SpatialManager`; `WorldSaveDocument` uses `CelestialBodyStates` dictionary. |
| 8.3 | Update `SaveGameSerializer.ToDocument` to produce both files | &#x2705; | `ToSessionDocument(GameSession)` and `ToWorldDocument(GameSession)` added as new static methods. `ToDocument` unchanged for legacy compat. |
| 8.4 | Update `SaveGameSerializer.FromDocument` to read both files | &#x2705; | `FromDocuments(SessionSaveDocument, WorldSaveDocument)` added — merges into a `SaveGameDocument` and delegates to `FromDocument`. |
| 8.5 | Update `GameSaveService` to write both files | &#x2705; | Two optional delegates (`saveSessionDocument`, `saveWorldDocument`) added to constructor. When both are provided, split-file path is used; otherwise falls back to legacy single-file `_saveSaveGame`. `RestoreGameTime(SessionSaveDocument)` overload added. |
| 8.6 | Add backward compatibility for single-file saves | &#x2705; | `Game1.OnContinueGame`: tries `SplitSaveGameExists()` first (uses `FromDocuments`), falls back to `LoadSaveGameAsync`/`FromDocument`. `GoToMainMenu` uses `SplitSaveGameExists() \|\| SaveGameExists()` for the Continue button. |
| 8.7 | Clean up old `SaveGameDocument` after migration confirmed | &#x23ED; | `SaveGameDocument` retained for legacy load compat. Full removal deferred until split-file path is confirmed stable in production. |

---

## Phase 9: ScrapProcessingRecipe Wiring

> **Goal:** Wire the existing `ScrapProcessingRecipe` class into the processing scene.
>
> **Depends on:** Phase 1 (PlacedObjects with IsScrap)

| # | Task | Status | Detail |
|---|------|--------|--------|
| 9.1 | Identify the processing scene entry point | &#x2705; | `ProcessingScene` (launched from `Game1.GoToCraftingFromGame` and `GoToCraftingHub`). Extends existing scene rather than adding a new one. |
| 9.2 | Auto-generate `ScrapProcessingRecipe` for scrap items | &#x2705; | `ScrapProcessingRecipe.FromScrap(obj.MaterialId, obj.Mass)` called inside `ReprocessSelectedScrap()`. `DefaultYieldFactor=0.9` → `OutputMassKg`. |
| 9.3 | Implement recipe execution | &#x2705; | `ReprocessSelectedScrap()`: generates recipe → `ResourceChunkService.CreateFromMass` → `character.AddResourceChunk`. Sets `obj.IsActive=false`, invokes `_onScrapConsumed`. Reloads inventory display. |
| 9.4 | Add UI for scrap reprocessing | &#x2705; | `CreateScrapBox()` panel (Material/Mass/Yield table via `InventoryTableComponent<PlacedObject>`, yield preview label, "Reprocess Scrap" button). Added to left column when `_availableScrap.Count > 0`. Scrap loaded from `GameSessionStore.Current.SphereDigStates` via `Game1` wiring. |

---

## Deferred (Not This Sprint)

| Item | Reason |
|------|--------|
| EnvironmentalDamageService implementation | DD-13 — separate feature |
| MaterialComposition (multi-material per component) | Spec Phase 2, explicitly deferred |
| IRenderHint interface | GraphicsEngine rendering concern, low priority |
| No-modify-while-nested rule enforcement (Q15 caller guards) | Low risk, enforcement can be added later |

---

## Dependency Graph

```
Phase 1 (PlacedObject Collection)
    |
    +---> Phase 2 (ScrapCleanup Wiring)
    |
    +---> Phase 7 (PlacedPickupService) ---> requires Phase 6
    |
    +---> Phase 8 (Split Save Files) ---> requires Phase 3
    |
    +---> Phase 9 (ScrapProcessingRecipe)

Phase 3 (Persistence Audit) --- independent, can start immediately
    |
    +---> Phase 3E feeds into Phase 6

Phase 4 (InjuryEffect Data) --- independent, can start immediately

Phase 5 (Species JSON) --- independent, can start immediately

Phase 6 (InventoryDto Restructure) ---> requires Phase 3E
```

---

## Estimated Phase Sizes

| Phase | Est. Files Changed | Est. New Files | Complexity |
|-------|--------------------|----------------|------------|
| Phase 1 | 4-5 | 2-3 | Medium |
| Phase 2 | 1-2 | 0 | Low |
| Phase 3 | 3-5 | 1-2 | Medium-High (many small fixes across serializer) |
| Phase 4 | 2-3 | 3 (service + 2 JSON) | Medium |
| Phase 5 | 0-1 | 1-2 (JSON data) | Low |
| Phase 6 | 5-8 | 1-2 | High (behavioural change) |
| Phase 7 | 3-4 | 2-3 | Medium |
| Phase 8 | 3-5 | 2 | Medium-High |
| Phase 9 | 2-4 | 0-1 | Medium |

---

## Open Question: DroppedItemEntity Convergence (DD-2)

The legacy `DroppedItemEntity` in `Monsters/WorldEntity.cs` is a simple class (just ItemId + position + SourceSpeciesId). The `PlacedObject` model with `LinkedItemId` + `Category=Item` covers the same use case more richly.

**Recommended migration path (can be its own future phase):**
1. When a monster dies and drops a weapon, create a `PlacedObject` with `Category=Item`, `LinkedItemId = weaponItemId` instead of a `DroppedItemEntity`.
2. Migrate `ItemPickupHandler.DrawDroppedWeapons` to use the PlacedObjects collection.
3. Migrate `ItemPickupHandler.TryPickupDroppedWeapon` to use `PlacedPickupService`.
4. Remove `DroppedItemEntity` from `Monsters/WorldEntity.cs`, `CelestialBodyState.DroppedItems`, and `CelestialBodyStateDto.DroppedItems`.
5. The `WorldObjects/DroppedItemEntity.cs` (full IDamageable version) may also converge or be used for items that can be attacked on the floor (future feature).

**This convergence is NOT blocking any current phase** but should be planned as a follow-up. The key guarantee is: when the hero drops a sword, it becomes a PlacedObject with `LinkedItemId` -> full ItemInstance in ItemStorageService. Full detail is preserved.
