# Issue 11 — Inventory Command Adapters

**Severity:** Medium  
**Refactor stage:** 2  
**Depends on:** Core `Commands/` existing pattern  
**Related:** Issue 12 (crafting scenes duplicate flows)

---

## 1. Deep dive — current architecture

### UI panel

[InventoryPopupPanel.cs](../../../../RandomDungeonFighter.GraphicsEngine/UI/ResusableControls/InventoryPopupPanel.cs) (~1,328 lines):

- Nez `Table` UI, inspect formatters
- Actions via injected `Func<..., Task<bool>>` for equip, unequip, drop

### Controller wiring

`DungeonInventoryController` connects panel callbacks to `CharacterService` and Core command dispatcher (`CharacterService` builds `CommandDispatcher` with equip handlers).

### Rules location

Business rules **are** in Core (`CharacterService`, command handlers) — Graphics owns **wiring and async UI flow**.

### Problem nuance

Not a “UI owns rules” violation — a **wiring surface area** violation: 1,300 lines of presentation + callback plumbing duplicated in crafting scenes.

---

## 2. Problem analysis

**Why it matters**

- Second host (editor, server tool) cannot reuse Nez panel.
- Equip/drop error handling duplicated per scene.
- Testing inventory requires UI callbacks or Nez host.

**Future failure modes**

- Crafting scene equip diverges from dungeon inventory behavior

---

## 3. Target design

### Core commands (extend existing)

Use `RandomDungeonFighter.CoreGameEngine/Commands/`:

```csharp
public sealed record EquipItemCommand(EntityId CharacterId, EntityId ItemId, EquipSlot Slot);
public sealed record DropItemCommand(EntityId CharacterId, EntityId ItemId, int WorldTileX, int WorldTileY);
```

Handlers already pattern-matched in `CharacterService` — add if missing.

### Graphics adapter

`InventoryUiAdapter` (thin):

- Methods: `Task<CommandResult> EquipAsync(...)`, maps to dispatcher
- Panel receives adapter interface, not raw `Func`

### View model (read-only)

`InventoryPanelModel` built from `CharacterService` snapshot for display — panel does not query services directly.

---

## 4. Implementation plan

1. Inventory audit: list all `Func` callbacks on panel; map to commands.
2. Add missing command records + handlers in Core.
3. Create `InventoryUiAdapter` in `GraphicsEngine/Services/`.
4. Refactor `InventoryPopupPanel` to depend on adapter + model.
5. Update `DungeonInventoryController` to build model each open.
6. Repeat adapter pattern for `AssemblyCanvasScene` equip paths (Issue 12 subset).

### Tests

- Core: command handler tests (equip invalid slot, drop on non-walkable tile)
- Graphics: panel tests with fake adapter (no Nez) — optional lightweight

---

## 5. Acceptance criteria

- [ ] Panel has no direct `CharacterService` reference.
- [ ] Equip/drop/dispatch go through command types documented in Core.
- [ ] Duplicate `Func` wiring removed from `DungeonInventoryController`.

---

## 6. Risks

**Change size:** Medium | **Risk:** Medium — inventory regressions
