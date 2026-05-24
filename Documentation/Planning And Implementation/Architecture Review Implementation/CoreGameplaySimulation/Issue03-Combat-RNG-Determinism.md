# Issue 03 — Combat RNG Determinism

**Severity:** Medium  
**Refactor stage:** 1  
**Depends on:** None  
**Related:** Issue 16, `IMultiplayerIntegrityService`, Issue 19

---

## 1. Deep dive — current architecture

### Injected RNG (good pattern)

`CombatService` accepts optional `Random?` and defaults to `new Random()` per instance:

```30:41:RandomDungeonFighter.CoreGameEngine/Combat/CombatService.cs
    public CombatService(
        ...
        Random? rng = null,
        ...)
    {
        _rng = rng ?? new Random();
```

### Static shared RNG (problem)

| Location | Field |
|----------|--------|
| `CreatureMeleeCombatService` | `private static readonly Random s_sharedRng` — used when ctor `rng` is null |
| `CreatureEntity` | `private static readonly Random s_combatRng` — internal combat rolls |

Other non-combat `new Random()` in `CharacterService`, `CharacterSelectionController` — separate concern (Issue 16).

### Pipeline determinism

`DamagePipelineService` uses injected `_rng` from `CombatService`. `CombatContactPartSelector` documents deterministic selection **given an external roll** — good for tests when roll is fixed.

### Test impact

Parallel test runs share static RNG state → order-dependent flakes. Replay cannot reproduce combat without capturing static seed.

---

## 2. Problem analysis

**Why it matters**

- Violates project goal: deterministic crafting/item hashing exists; combat should not be the exception.
- Blocks `IMultiplayerIntegrityService` hash stability for combat outcomes.

**Future failure modes**

- CI flakes on melee tests
- Cannot build combat regression fixtures

---

## 3. Target design

### Option A (minimal): Session-scoped `Random`

- `GameSession` or `DungeonCombatPipeline` owns `Random` created from `RunSeed`.
- Pass into `CombatService`, `CreatureMeleeCombatService`, and remove static fields on `CreatureEntity` (pass RNG into methods that need rolls).

### Option B (cleaner): `IRandom` abstraction

```csharp
public interface IRandom
{
    int Next(int minValue, int maxValue);
    double NextDouble();
}
```

Adapter `SystemRandomAdapter : IRandom` wraps `Random`. Tests use `SeededRandom` with fixed sequence.

**Recommendation:** Option A for stage 1; Option B if multiplayer desync work is scheduled soon.

### Construction wiring

`DungeonCombatPipeline` / `Game1` bootstrap:

```csharp
var combatRng = new Random(session.RunSeed ^ 0xC0MBAT);
var combatService = new CombatService(..., combatRng);
var creatureMelee = new CreatureMeleeCombatService(combatService, monsters, species, combatRng);
```

---

## 4. Implementation plan

1. Add `RunSeed` (int or long) to `GameSession` / `SessionConfig` if not present; document generation for new runs.
2. Remove `s_sharedRng` from `CreatureMeleeCombatService`; require ctor RNG (or take from session factory).
3. Refactor `CreatureEntity` combat rolls to accept `Random` parameter from caller instead of `s_combatRng`.
4. Update `DungeonGameScene.Bootstrap` / `DungeonCombatPipeline` to create and share one RNG per run.
5. Update unit tests to pass `new Random(12345)`.
6. Add test: two `CombatService` instances with same seed produce identical `ResolveCombat` outcome for fixed target/source.

### Files to modify

- `CreatureMeleeCombatService.cs`
- `CreatureEntity.cs` (combat roll call sites)
- `DungeonCombatPipeline.cs`, `Game1.cs` (wiring)
- All tests constructing `CombatService` without seed

### Do not change

- `MaterialResolver` coordinate hashing (already deterministic, unrelated)

---

## 5. Acceptance criteria

- [ ] Zero `static readonly Random` in `Combat/` and `CreatureEntity` combat paths.
- [ ] Integration test: seeded combat produces identical `DamageReport` totals on repeat.
- [ ] Full unit test suite passes with parallel execution enabled.

---

## 6. Risks

**Change size:** Small–Medium  
**Risk:** Low — behavior unchanged if host still uses time-based seed for new runs; only testability improves when seed fixed.
