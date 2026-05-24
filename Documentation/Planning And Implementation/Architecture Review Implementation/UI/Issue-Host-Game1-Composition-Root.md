# Host — Game1 Composition Root (Major Finding #10)

**Severity:** Medium  
**Refactor stage:** 3  
**Issue ID:** Host (maps to review major finding #10, not detailed issue #10)  
**Depends on:** Issue 18 (definitions), Issue 04 (multiplayer)  
**Related:** Issue 12, [Issue-Host vs Issue10](../InputHandling/Issue10-GameplayInputMask-Policy.md)

---

## 1. Deep dive — current architecture

### Role

[Game1.cs](../../../../RandomDungeonFighter.GraphicsEngine/Game1.cs) (~893 lines) is the Nez `Core` subclass and **composition root**:

- Constructs `StubPartDefinitionService`, `GameDataSeeder`, item facade graph
- Wires `DesktopStorageClient`, `CharacterService`, `GameSaveService`
- Owns `MultiplayerManager`, scene transitions (`OnSaveGame`, `OnContinueGame`)
- Caches `GameSettings`, fullscreen toggles

### Coupling

| Dependency | Layer | Note |
|------------|-------|------|
| DAL `DesktopStorageClient` | Data | Appropriate for executable host |
| Core stubs | Core | Issue 18 — not DAL JSON |
| Scene types | Graphics | Direct `new DungeonGameScene(...)` |

### Risk

Every new global service added to `Game1` increases startup coupling and test cost. Alternate hosts (headless server, Stride port) would fork `Game1`.

---

## 2. Problem analysis

**Why it matters**

- Violates “Graphics presents, Core simulates, DAL persists” at the **wiring** layer — all three mixed in one type.
- Continue/save paths in `Game1` duplicate knowledge also in scenes.

**Future failure modes**

- Circular init order bugs
- Cannot run Core integration tests with same wiring as production without copying `Game1`

---

## 3. Target design

### Optional host project

`RandomDungeonFighter.Host` (executable):

- References Graphics + DAL + Core
- `Program.cs` → `Game1` or future engine entry

### Service registry

```csharp
public sealed class GameRuntimeServices
{
    public CharacterService Characters { get; }
    public GameSaveService Save { get; }
    public IDefinitionStore Definitions { get; }
    public IMultiplayerSessionSync Multiplayer { get; }
    // factory: GameRuntimeServices.Create(DesktopStorageClient storage, GameSettings settings)
}
```

`Game1` becomes:

- Window / Nez lifecycle
- Builds `GameRuntimeServices` once
- Passes into scenes

### Scene factory

`IDungeonSceneFactory` creates `DungeonGameScene` with required services — eases testing with fakes.

---

## 4. Implementation plan

1. Extract `GameRuntimeServices` builder from `Game1` constructor region (no behavior change).
2. Move save/continue methods to `SaveContinueFlow` using services (called by `Game1` and tests).
3. After Issue 18, builder loads definitions from DAL not stubs.
4. Consider `Host` project split only when second entry point needed — document as optional Phase 2.

---

## 5. Acceptance criteria

- [ ] `Game1` ≤ 400 lines (lifecycle + scene stack only).
- [ ] `GameRuntimeServices` constructible in integration tests without Nez window.
- [ ] Single place documents service lifetimes (singleton vs per-run).

---

## 6. Risks

**Change size:** Medium–Large | **Risk:** Medium — init order
