# Issue 16 — World / Run Seed Threading

**Severity:** Low (positive baseline with gaps)  
**Refactor stage:** 1–2  
**Depends on:** Issue 03  
**Related:** [MaterialResolver.cs](../../../../RandomDungeonFighter.CoreGameEngine/World/Generation/MaterialResolver.cs), Issue 15

---

## 1. Deep dive — current architecture

### Deterministic systems (existing)

| System | Mechanism |
|--------|-----------|
| Material placement | Coordinate hash + seed in `MaterialResolver` |
| Item structure | `DeterministicOrdering`, `DeterministicItemHasher` |
| Crafting/processing | `ProcessingMetrics.Deterministic` |
| Mining yield | `MiningYieldService` hash from region + seed |
| Combat contact selection | External roll when provided |

### Non-deterministic gaps

- `new Random()` in `CharacterService`, `CharacterSelectionController`
- Static combat RNG (Issue 03)
- `GameSession` may not expose single `RunSeed` consumed everywhere

---

## 2. Problem analysis

**Why it matters**

- “Same seed → same dungeon” tests fail if any subsystem uses unrelated RNG.
- Multiplayer desync detection needs one seed hierarchy.

**Future failure modes**

- Flaky gen regression tests
- Cannot reproduce bug reports

---

## 3. Target design

### Seed hierarchy

```text
RunSeed (session)
  ├─ WorldGenSeed = Hash(RunSeed, "world")
  ├─ CombatSeed = Hash(RunSeed, "combat")   // Issue 03
  ├─ LootSeed = Hash(RunSeed, "loot")
  └─ CharacterRosterSeed (menus only)
```

Store `RunSeed` on `GameSession` / `SessionConfig` at run start; pass to generators and services.

### API

```csharp
public readonly record struct GenerationSeed(int Value);
```

All `Random` instances created via `RandomSeedUtil.Create(GenerationSeed, string salt)`.

---

## 4. Implementation plan

1. Add `RunSeed` to session config; assign on new game in `GameStartPipeline`.
2. Thread into `MaterialResolver`, `DungeonLevelGenerator`, `MiningYieldService`.
3. Complete Issue 03 for combat subtree.
4. Replace ad hoc `new Random()` in character creation with derived seed.
5. Add integration test: two sessions same `RunSeed` → identical material at fixed coordinate.

---

## 5. Acceptance criteria

- [ ] Documented seed tree in `DungeonGen/README` or spec.
- [ ] No unseeded `Random` in world gen or combat paths.
- [ ] Golden test for material hash at (x,y,z) with fixed seed.

---

## 6. Risks

**Change size:** Medium | **Risk:** Low
