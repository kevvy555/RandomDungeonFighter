# Issue 17 — SaveGameSerializer Decomposition

**Severity:** High  
**Refactor stage:** 2–3  
**Depends on:** [PersistanceFixes G1–G8](../Persistence%20Save%20Continue%20Consistency%20Audit/PersistanceFixes/)  
**Related:** Issue 01 (controller snapshot), [PersistenceConsistencyAudit](../Persistence%20Save%20Continue%20Consistency%20Audit/PersistenceConsistencyAudit.md)

---

## 1. Deep dive — current architecture

### Monolith

[SaveGameSerializer.cs](../../../../RandomDungeonFighter.CoreGameEngine/Gameplay/Persistence/SaveGameSerializer.cs) (~1,265 lines, static methods):

- Session + world + dig states + monsters + doors + placed objects + chunks
- Parallel partial mappers: `DtoMapping_Character`, `DtoMapping_Item`, `DtoMapping_Session`

### Coordination

[GameSaveService.cs](../../../../RandomDungeonFighter.CoreGameEngine/Services/Persistence/GameSaveService.cs):

1. Flush items
2. Save character
3. Definitions (optional)
4. Session bundle via injected `Func`

### Known gaps (audit)

| Gap | Doc |
|-----|-----|
| Traversal / controller mode | [G1](../Persistence%20Save%20Continue%20Consistency%20Audit/PersistanceFixes/G1-TraversalModeAndControllerSnapshot.md) |
| Scenario/objectives | G2 |
| Stamina | G3 |
| Partial voxel HP | G4 |
| Item durability | G5–G7 |
| E2E coverage | G8 |

`ControllerSnapshot` exists for in-memory scene transitions but **is not** in save DTO today.

---

## 2. Problem analysis

**Why it matters**

- Any field added to gameplay requires touching giant serializer → merge conflicts, missed fields.
- Continue bugs are serializer omissions, not DAL IO failures (per audit).
- Versioning/backward compat hard to reason about.

**Future failure modes**

- Silent data loss on save
- Cannot migrate save format incrementally

---

## 3. Target design

### Per-aggregate serializers

```csharp
public interface ISessionStateSerializer
{
    int Version { get; }
    SessionSaveDocument ToDto(GameSession session, GameSessionController controller);
    void ApplyToSession(SessionSaveDocument dto, GameSession session, GameSessionController controller);
}

public interface IWorldDigStateSerializer { ... }
public interface ICelestialBodyStateSerializer { ... }
```

Orchestrator:

```csharp
public sealed class SaveGameComposer
{
    public SaveGameDocument Compose(SaveCompositionContext ctx);
    public void Hydrate(SaveGameDocument doc, SaveHydrationContext ctx);
}
```

### Versioning

- `SaveGameDocument.FormatVersion` increment per breaking change
- Each serializer handles its subsection version; missing sections → defaults (backward compat)

### Relationship to G1–G8

Implement G1–G4 as **first serializers fields**, not ad hoc blocks in monolith. Use existing PersistanceFixes docs as sub-task specs.

---

## 4. Implementation plan

### Phase 1 — Extract without behavior change

1. Create `Gameplay/Persistence/Serializers/` folder.
2. Move session-related static methods to `SessionStateSerializer` — delegate from `SaveGameSerializer`.
3. Move world/dig methods to `WorldDigStateSerializer`.
4. Run existing save/load integration tests.

### Phase 2 — G1 controller DTO

1. Implement per [G1 doc](../Persistence%20Save%20Continue%20Consistency%20Audit/PersistanceFixes/G1-TraversalModeAndControllerSnapshot.md).
2. `SessionStateSerializer` owns `ControllerStateDto` section.

### Phase 3 — Compose and shrink monolith

1. Replace `SaveGameSerializer` public API with `SaveGameComposer` facade.
2. Mark old static methods obsolete; remove when call sites migrated.
3. Execute G2–G8 in audit order (see PersistanceFixes README).

### Phase 4 — Tests

- Round-trip per serializer with minimal fixtures
- Full E2E per G8
- Backward load of saves without new sections

### Files to create

- `Serializers/ISessionStateSerializer.cs`, `SessionStateSerializer.cs`
- `Serializers/IWorldDigStateSerializer.cs`, `WorldDigStateSerializer.cs`
- `Serializers/SaveGameComposer.cs`
- `Models/ControllerStateDto.cs` (G1)

---

## 5. Acceptance criteria

- [ ] `SaveGameSerializer.cs` removed or &lt; 200 lines facade.
- [ ] G1–G4 acceptance criteria from PersistanceFixes met.
- [ ] Split save + continue E2E test passes (G8).
- [ ] Older save files still load.

---

## 6. Risks

**Change size:** Large | **Risk:** High — player save data

**Rollback:** Keep monolith behind feature flag until composer parity proven.
