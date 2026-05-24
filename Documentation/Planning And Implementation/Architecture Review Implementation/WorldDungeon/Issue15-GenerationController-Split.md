# Issue 15 — GenerationController Split

**Severity:** Medium  
**Refactor stage:** 2  
**Depends on:** None  
**Related:** Issue 12 (`DungeonGenerationScene`), [DungeonLevelGenerator.cs](../../../../RandomDungeonFighter.CoreGameEngine/DungeonGen/Generation/DungeonLevelGenerator.cs)

---

## 1. Deep dive — current architecture

### GenerationController (~721 lines)

[GenerationController.cs](../../../../RandomDungeonFighter.CoreGameEngine/Gameplay/Session/GenerationController.cs):

- UI slider indices (`SettingIndex`, `SegmentSizeIndex`, …)
- Min/max clamp constants for tooling
- Methods that invoke `DungeonLevelGenerator`, `DungeonDensityGenerator`, scenario builders
- Lives in Core but serves **generation scene** tuning

### Pure generators

`DungeonGen/Generation/*` — graph algorithms, density, stairs, rooms — largely separable from UI indices.

### Consumer

`DungeonGenerationScene` reads/writes controller indices on button/slider events.

---

## 2. Problem analysis

**Why it matters**

- Cannot call generation from tests or server without constructing UI state machine.
- Tuning defaults duplicated between scene and controller constants.
- Violates “definitions vs runtime” — tuning should be data (JSON or `DungeonGenerationSettings` document).

**Future failure modes**

- New gen parameter added to scene but not serializer
- CLI world gen impossible

---

## 3. Target design

### Data

```csharp
public sealed class DungeonGenerationSettings
{
    public int RoomCount { get; init; }
    public int SegmentSizeTiles { get; init; }
    // all parameters currently spread across indices
    public static DungeonGenerationSettings Default { get; }
}
```

Persistable, JSON-serializable for editor tools.

### API

```csharp
public interface IDungeonGenerator
{
    GenerationResult Generate(DungeonGenerationSettings settings, GenerationSeed seed);
}
```

Existing `DungeonLevelGenerator` methods become implementation details.

### Adapter

`GenerationController` shrinks to:

- Hold current `DungeonGenerationSettings`
- Map slider index → settings mutation (Graphics scene calls adapter)
- Or replace entirely with scene binding to settings DTO

---

## 4. Implementation plan

1. Extract all tunable fields from `GenerationController` into `DungeonGenerationSettings`.
2. Add static `FromController(GenerationController)` for migration.
3. Implement `DungeonGeneratorFacade` wrapping existing generator calls.
4. Update `DungeonGenerationScene` to mutate settings object.
5. Add unit test: fixed settings + seed → stable room count / hash.
6. Wire `GameStartPipeline` to accept `DungeonGenerationSettings` instead of reading controller indices.

### Files to create

- `DungeonGen/Layout/DungeonGenerationSettings.cs`
- `DungeonGen/Generation/IDungeonGenerator.cs`
- `DungeonGen/Generation/DungeonGeneratorFacade.cs`

### Files to modify

- `GenerationController.cs` — deprecate or thin adapter
- `DungeonGenerationScene.cs`
- `GameStartPipeline.cs`

---

## 5. Acceptance criteria

- [ ] Generation runnable with `DungeonGenerationSettings` + seed without `GenerationController`.
- [ ] Scene only manipulates settings DTO, not algorithm constants.
- [ ] At least one golden-hash test for generation output.

---

## 6. Risks

**Change size:** Medium | **Risk:** Low–Medium — UI binding churn
