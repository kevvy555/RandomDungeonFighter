# MVP Dungeon Objective Baseline — Implementation Plan

**Source Requirements:** `MVP_Requirements_Dungeon_Objective_Baseline.md`  
**Date:** 2025-07-11  
**Status:** Implemented — all phases complete, build verified

---

## Section 1 — Summary of Clarifications and Architecture

This section captures every question raised during analysis, the decision made, and the architectural rationale.

### 1.1 Room Role vs RoomType

**Question:** The existing `RoomType` enum in `DungeonStructures.cs` already contains `Normal`, `Treasure`, `Monster`, `Boss`, `Puzzle`. The spec (§5.1) demands that geometry and gameplay meaning remain separate. Should we create a distinct `RoomRole` enum or reuse `RoomType`?

**Decision:** Reuse the existing `RoomType` enum as-is. It already contains the values needed for MVP (`Normal`, `Boss`). A separate `RoomRole` enum can be introduced later if the system grows beyond what `RoomType` covers.

**Rationale:** Keeps MVP scope minimal. `RoomType` is already a field on `PlacedRoom`. The scenario layer will store a mapping of `PlacedRoom.Id ? RoomType`, giving us the separation without a new enum.

---

### 1.2 Boss Room Selection Heuristic

**Question:** How should the single boss room be selected from the generated rooms?

**Decision:** Random room on the deepest level of each dungeon. If the deepest level has multiple rooms, one is chosen at random using the dungeon seed. If the deepest level has no rooms, walk upwards until a level with rooms is found.

**Rationale:** Deepest level is thematically appropriate (boss guards the deepest part). Random selection within that level keeps it unpredictable.

---

### 1.3 Room Stable Identity (RoomInfo Id)

**Question:** `SphereDungeonLayout.RoomInfo` has no `Id` field, but `PlacedRoom` does. The spawner and scenario systems use `RoomInfo`. How should we bridge the identity?

**Decision:** Add an `int Id` field to `RoomInfo` and pass the `PlacedRoom.Id` through at creation time (line 569 of `DungeonLevelGenerator.cs`). This gives every `RoomInfo` a stable identity that matches its `PlacedRoom`.

**Rationale:** Minimal change, single source of truth for room identity, and the `PlacedRoom.Id` is already available at the point where `RoomInfo` is constructed.

---

### 1.4 Boss Name Generation

**Question:** How should boss and monster names be generated?

**Decision:** Simple random word-list combiner. Three lists of 100 orc-themed name parts each (first name, middle name, last name). Boss names use all three parts concatenated (e.g., "Grakthar Mog Skullrender"). Normal monsters get a single first-name part (e.g., "Thog"). Names are unique within a dungeon run — the generator tracks used names and rerolls on collision.

**Rationale:** Meets the spec requirement (§4.15.1, §4.15.2) with minimal complexity. Lists can be expanded or replaced later.

---

### 1.5 Ingot Reward Materials

**Question:** Which materials are eligible as dungeon completion rewards?

**Decision:** All materials with `MaterialCategory.RefinedMetal` are eligible. This is a **change from the original spec** which said "ingots" — the clarified scope includes iron, steel, mithril, refined iron, and pure iron.

**Rationale:** Uses the existing `MaterialCategory` enum for selection. Broader material pool makes rewards more interesting even in MVP.

---

### 1.6 Dungeon Completion Record Persistence

**Question:** Should completion records be a simple text string or structured data?

**Decision:** Structured data. A `DungeonCompletionRecord` class stored as a `List<DungeonCompletionRecord>` on `Character`. Serialised via a new `DungeonCompletionRecordDto` in `CharacterDto`. The records live on the character in memory during gameplay and persist when the game is saved.

**Fields:**
- `DungeonName` (string)
- `CompletedAtUtc` (DateTime)
- `Difficulty` (int)
- `BossName` (string)
- `BossStrength` (double — sum of STR/DEX/INT or equivalent power metric)

**Rationale:** Structured data is forward-compatible and serialises cleanly with the existing JSON DTO pipeline.

---

### 1.7 Dungeon Scope — Per-Dungeon Scenarios

**Question:** When multiple dungeons are generated within a single celestial body, does each get its own scenario/objective?

**Decision:** Yes. Each generated dungeon (identified by `DungeonIndex`) gets its own `DungeonScenario` with its own objective, boss, difficulty, and completion state. Completion of one dungeon does not affect another.

**Rationale:** Matches spec §4.23 ("completion must be tracked per dungeon").

---

### 1.8 Objective State Transition — NotStarted ? InProgress

**Question:** When does the objective move from `NotStarted` to `InProgress`?

**Decision:** When the player enters the dungeon (i.e., when the `DungeonGameScene` starts / the gameplay session begins for that dungeon). This means all dungeon objectives for the current celestial body move to `InProgress` on scene entry.

**Rationale:** Simplest trigger for MVP. The player has committed to the dungeon by entering it.

---

### 1.9 Objective Display Text

**Question:** What format should the objective text use?

**Decision:** `"Kill {BossName} in {DungeonName}"` — e.g., `"Kill Grakthar Mog Skullrender in Orc Lair 1"`.

---

### 1.10 Dungeon Naming Convention

**Question:** How should dungeons be named?

**Decision:** For MVP, all dungeons use the theme name with a sequential number: `"Orc Lair 1"`, `"Orc Lair 2"`, etc. The number corresponds to `DungeonIndex + 1`. This makes multi-dungeon celestial bodies easy to distinguish during testing.

---

### 1.11 Difficulty Value

**Decision:** Integer value 1–10. Computed during dungeon generation as:

```
difficulty = clamp(dungeonLevelCount / 2 + random(-1, 2), 1, 10)
```

This gives a loose positive correlation with dungeon size but includes random variation per the spec (§4.2).

---

### 1.12 Reward Scaling Formula

**Decision:** Ingot reward generation uses the following approach:

- **Number of distinct material types:** `random(1, min(3, eligibleMaterialCount))`
- **Base weight per type (kg):** `difficulty * 1.5`
- **Random variation:** `±50%` (multiply base by `random(0.5, 1.5)`)
- **Minimum total weight:** 1.0 kg (floor, so trivial dungeons still reward something)

Materials are selected randomly from all `RefinedMetal` category definitions.

---

### 1.13 Boss Physical Size

**Decision:** Boss monsters are a distinct species (`orc_boss`) with body part slot dimensions 25%+ larger than normal orcs. The boss is physically larger because the `SpeciesBodyGenerator` produces genuinely larger body parts — no sprite scaling is applied. Collision radius for **all** monsters is derived from actual generated body dimensions (widest body part), so the boss naturally has a larger collision circle.

---

### 1.14 Project Boundary Summary

| Layer | Responsibility |
|---|---|
| **Core** | All enums, models, scenario, objective, name generator, reward generator, boss spawn logic, completion record, objective state machine, wiring |
| **GraphicsEngine** | Dungeon Info HUD panel, completion overlay, boss sprite scaling, wiring HUD to scenario |
| **DataAccess** | `DungeonCompletionRecordDto` in `CharacterDto`, mapping in `DtoMapping_Character` |

---

## Section 2 — Implementation Plan

### Phase 1 — Core Enums and Models

#### [x] Step 1.1: New enum `DungeonTheme`
**File:** `CoreGameEngine/Dungeon/DungeonTheme.cs` (new)
```
enum DungeonTheme { OrcLair }
```

#### [x] Step 1.2: New enum `MonsterTier`
**File:** `CoreGameEngine/Monsters/MonsterTier.cs` (new)
```
enum MonsterTier { Normal, Boss }
```

#### [x] Step 1.3: New enum `ObjectiveType`
**File:** `CoreGameEngine/Dungeon/ObjectiveType.cs` (new)
```
enum ObjectiveType { KillBoss }
```

#### [x] Step 1.4: New enum `ObjectiveState`
**File:** `CoreGameEngine/Dungeon/ObjectiveState.cs` (new)
```
enum ObjectiveState { NotStarted, InProgress, Completed }
```

---

### Phase 2 — Room Identity Bridge

#### [x] Step 2.1: Add `Id` to `RoomInfo`
**File:** `CoreGameEngine/Storage/DungeonGen/Models/SphereDungeonLayout.cs` (modify)

Change the `RoomInfo` record struct to include `int Id` as the first parameter:
```
RoomInfo(int Id, int LevelIndex, long CenterAbsX, long CenterAbsY, int RadiusTiles, RoomShape Shape, int DungeonIndex = 0)
```

#### [x] Step 2.2: Pass `PlacedRoom.Id` to `RoomInfo`
**File:** `CoreGameEngine/Storage/DungeonGen/DungeonLevelGenerator.cs` (modify)

Line 569 — pass the `id` variable (which is `PlacedRoom.Id`) as the first argument to `RoomInfo`.

#### [x] Step 2.3: Update all `RoomInfo` consumers
Any code that constructs or destructures `RoomInfo` must be updated for the new first parameter. This includes `MonsterSpawner.SpawnForLevel` parameter types (positional access if any) and any pattern-matching on `RoomInfo`.

---

### Phase 3 — Dungeon Scenario Layer

#### [x] Step 3.1: New class `DungeonObjective`
**File:** `CoreGameEngine/Dungeon/DungeonObjective.cs` (new)

```csharp
public sealed class DungeonObjective
{
    public ObjectiveType Type { get; }
    public ObjectiveState State { get; private set; }
    public int TargetRoomId { get; }
    public EntityId? TargetMonsterId { get; set; }
    public string DisplayText { get; set; }

    // State transitions
    public void Activate()       // NotStarted ? InProgress
    public bool Complete()       // InProgress ? Completed (returns false if already completed)
}
```

Key behaviour:
- `Complete()` is guarded — returns `false` if already `Completed` (spec §4.22).
- `TargetMonsterId` is set after the boss spawns (may happen lazily when the boss room's level is first entered).

#### [x] Step 3.2: New class `DungeonScenario`
**File:** `CoreGameEngine/Dungeon/DungeonScenario.cs` (new)

```csharp
public sealed class DungeonScenario
{
    public int DungeonIndex { get; }
    public string DungeonName { get; }
    public DungeonTheme Theme { get; }
    public int Difficulty { get; }
    public DungeonObjective Objective { get; }
    public bool IsCompleted { get; private set; }
    public IReadOnlyDictionary<int, RoomType> RoomRoles { get; }  // PlacedRoom.Id ? RoomType

    public void MarkCompleted()  // Sets IsCompleted, only once
}
```

#### [x] Step 3.3: New class `DungeonCompletionRecord`
**File:** `CoreGameEngine/Dungeon/DungeonCompletionRecord.cs` (new)

```csharp
public sealed class DungeonCompletionRecord
{
    public string DungeonName { get; init; }
    public DateTime CompletedAtUtc { get; init; }
    public int Difficulty { get; init; }
    public string BossName { get; init; }
    public double BossStrength { get; init; }
}
```

---

### Phase 4 — Room Role Assignment

#### [x] Step 4.1: New class `RoomRoleAssigner`
**File:** `CoreGameEngine/Dungeon/RoomRoleAssigner.cs` (new)

Static method:
```csharp
public static Dictionary<int, RoomType> AssignRoles(
    IReadOnlyList<SphereDungeonLayout.RoomInfo> rooms,
    IReadOnlyList<SphereDungeonLayout.LevelInfo> levels,
    int dungeonIndex,
    Random rng)
```

Algorithm:
1. Filter rooms and levels to the given `dungeonIndex`.
2. Find the deepest level (highest `Index` value).
3. Collect all rooms on that level.
4. If none, walk upward level by level until rooms are found.
5. Pick one room at random ? assign `RoomType.Boss`.
6. All remaining rooms ? `RoomType.Normal` (existing `Standard` equivalent).
7. Return the `Dictionary<int, RoomType>` keyed by `RoomInfo.Id`.

---

### Phase 5 — Name Generation

#### [x] Step 5.1: New class `OrcNameGenerator`
**File:** `CoreGameEngine/Monsters/OrcNameGenerator.cs` (new)

Contains:
- `private static readonly string[] FirstNames` — 100 orc first-name parts (guttural, harsh sounds)
- `private static readonly string[] MiddleNames` — 100 orc middle-name parts
- `private static readonly string[] LastNames` — 100 orc last-name parts (epithets, clan markers)
- `GenerateBossName(Random rng, HashSet<string> usedNames) ? string` — 3-part, unique
- `GenerateMonsterName(Random rng, HashSet<string> usedNames) ? string` — 1-part (from FirstNames), unique
- If all names in a list are exhausted, append a numeric suffix for uniqueness.

---

### Phase 6 — Boss Spawning

#### [x] Step 6.1: Add `MonsterTier` to `MonsterInstance`
**File:** `CoreGameEngine/Monsters/MonsterInstance.cs` (modify)

Add property:
```csharp
public MonsterTier MonsterTier { get; set; } = MonsterTier.Normal;
```

#### [x] Step 6.1a: New `OrcBoss` species in `InitialSpeciesData`
**File:** `CoreGameEngine/Physical/Species/InitialSpeciesData.cs` (modify)

Add a new `OrcBoss` static class alongside the existing `Orc` class:
- `SpeciesId = "orc_boss"`
- `DisplayName = "Orc Boss"`
- Body part slots use the same structure as `BuildOrcSlots()` but with all dimensions scaled by 1.25×+ via a new `BuildOrcBossSlots()` method.
- `MinTotalHeight = 2.125` (1.7 × 1.25), `MaxTotalHeight = 2.75` (2.2 × 1.25)
- `CombatProfile`: `BaseDamage = 30`, `AttackRange = 2.25`, higher vision
- `SpawnProfile`: `SpawnChance = 0.0` (never spawned by normal spawner), `BaseHealth = 240` (80 × 3), `BaseStatMax = 14` (7 × 2), `MaxPerLevel = 1`
- Register in `SeedAll()`

The boss is physically larger because its body parts are genuinely larger, not because of sprite scaling.

#### [x] Step 6.1b: Derive collision radius from actual body size
**File:** `CoreGameEngine/Monsters/MonsterSpawner.cs` (modify)

After body part generation (`_bodyGenerator.Generate()`), compute `CollisionRadius` from the creature's actual generated body dimensions rather than using the static spawn profile value:
```csharp
// Compute collision radius from the widest body part (torso width / 2)
monster.CollisionRadius = (float)(maxTorsoWidth / 2.0);
```
This applies to ALL monsters, not just bosses. Bosses are naturally larger because their species has larger body parts.

#### [x] Step 6.2: New method on `MonsterSpawner` — `SpawnBoss`
**File:** `CoreGameEngine/Monsters/MonsterSpawner.cs` (modify)

New public method:
```csharp
public MonsterInstance SpawnBoss(
    SphereDungeonLayout.RoomInfo bossRoom,
    int depthLevel,
    string bossName)
```

Logic:
- Uses `"orc_boss"` species for MVP (registered as a distinct species with larger body parts).
- Sets `MonsterTier = MonsterTier.Boss`.
- Collision radius is derived from actual body size (Step 6.1b), not hardcoded.
- Sets `Name = bossName` (3-part name from generator).
- Spawns at boss room centre.
- Generates body parts and weapon as normal via the species system.

#### [x] Step 6.3: Update `MonsterSpawner.SpawnForLevel` — exclude boss room
**File:** `CoreGameEngine/Monsters/MonsterSpawner.cs` (modify)

Add optional `int? excludeRoomId` parameter. When set, skip any room whose `Id` matches. This prevents normal monsters from spawning in the boss room (spec §4.18).

#### [x] Step 6.4: Update `MonsterService` — boss spawn orchestration
**File:** `CoreGameEngine/Monsters/MonsterService.cs` (modify)

New method:
```csharp
public MonsterInstance SpawnBossForScenario(
    DungeonScenario scenario,
    SphereDungeonLayout.RoomInfo bossRoom,
    int depthLevel)
```

- Calls `OrcNameGenerator.GenerateBossName()`.
- Calls `_spawner.SpawnBoss()`.
- Sets `scenario.Objective.TargetMonsterId` to the boss's `Id`.
- Sets `scenario.Objective.DisplayText` to `"Kill {bossName} in {scenario.DungeonName}"`.
- Adds the boss to the tracked monster list.

#### [x] Step 6.5: Apply unique 1-part names to normal monsters
**File:** `CoreGameEngine/Monsters/MonsterSpawner.cs` (modify)

In `CreateMonster`, after setting `Name = speciesDef.DisplayName`, override with a generated 1-part name from `OrcNameGenerator.GenerateMonsterName()`. The name generator (or a `HashSet<string>` passed in) ensures uniqueness within the dungeon.

---

### Phase 7 — Objective Completion Wiring

#### [x] Step 7.1: Boss death detection in `MonsterService.Update`
**File:** `CoreGameEngine/Monsters/MonsterService.cs` (modify)

The existing monster update loop already detects death (transitions to corpse). Add a check: if the dying monster's `Id` matches any active scenario's `Objective.TargetMonsterId`:

1. Call `scenario.Objective.Complete()`.
2. Call `scenario.MarkCompleted()`.
3. Generate rewards (see Phase 8).
4. Create a `DungeonCompletionRecord` and add it to the player's character.
5. Raise a new `DungeonCompletedEvent` (or invoke an `Action<DungeonScenario>` callback) so the GraphicsEngine can show the overlay.

#### [x] Step 7.2: Add event/callback for completion notification
**File:** `CoreGameEngine/Monsters/MonsterService.cs` (modify)

```csharp
public event Action<DungeonScenario>? DungeonObjectiveCompleted;
```

Fired once when a boss kill completes an objective. The GraphicsEngine subscribes to show the overlay.

---

### Phase 8 — Reward System

#### [x] Step 8.1: New class `IngotRewardGenerator`
**File:** `CoreGameEngine/Dungeon/IngotRewardGenerator.cs` (new)

```csharp
public static class IngotRewardGenerator
{
    public static List<(DefinitionId MaterialId, double WeightKg)> Generate(
        int difficulty,
        IDefinitionStore definitions,
        Random rng)
}
```

Algorithm:
1. Query `definitions` for all materials with `Category == MaterialCategory.RefinedMetal`.
2. Pick `random(1, min(3, count))` distinct materials.
3. For each: `weightKg = difficulty * 1.5 * random(0.5, 1.5)`, minimum 1.0 kg.
4. Return the list.

#### [x] Step 8.2: Drop rewards at boss position
**File:** `CoreGameEngine/Monsters/MonsterService.cs` (modify)

On boss death (after objective completion), call `IngotRewardGenerator.Generate()`. For each result, create a `ResourceChunkEntity` and add to the dropped-items list at the boss's world position (`X`, `Y`).

---

### Phase 9 — Character Completion Records

#### [x] Step 9.1: Add completion records to `Character`
**File:** `CoreGameEngine/Models/Character.cs` (modify)

```csharp
public List<DungeonCompletionRecord> CompletedDungeons { get; } = new();
```

#### [x] Step 9.2: New DTO class
**File:** `CoreGameEngine/Items/Persistence/Dto/CharacterDto.cs` (modify)

Add new inner class:
```csharp
public sealed class DungeonCompletionRecordDto
{
    public string DungeonName { get; set; } = "";
    public string CompletedAtUtc { get; set; } = "";
    public int Difficulty { get; set; }
    public string BossName { get; set; } = "";
    public double BossStrength { get; set; }
}
```

Add to `CharacterDto`:
```csharp
public List<DungeonCompletionRecordDto> CompletedDungeons { get; set; } = new();
```

#### [x] Step 9.3: Mapping
**File:** `CoreGameEngine/Items/Persistence/Mapping/DtoMapping_Character.cs` (modify)

- In `ToDto`: map `character.CompletedDungeons` ? `dto.CompletedDungeons`.
- In `ToDomain`: map `dto.CompletedDungeons` ? `character.CompletedDungeons`.
- DateTime serialised as ISO 8601 string (`"o"` format).

---

### Phase 10 — Session Integration

#### [x] Step 10.1: Store scenarios in `GameSession`
**File:** `CoreGameEngine/Gameplay/GameSession.cs` (modify)

Add property:
```csharp
public Dictionary<int, DungeonScenario> DungeonScenarios { get; } = new();
```

Keyed by `DungeonIndex`. Populated after dungeon generation.

#### [x] Step 10.2: Scenario creation after generation
**File:** `CoreGameEngine/Storage/DungeonGen/SphereDungeonGenerator.cs` or a new orchestrator (modify/new)

After `SphereDungeonGenerator.Generate()` completes, for each dungeon:
1. Call `RoomRoleAssigner.AssignRoles()` to determine room roles.
2. Identify the boss room from the role map.
3. Compute difficulty.
4. Create `DungeonObjective` targeting the boss room.
5. Create `DungeonScenario` with theme `OrcLair`, name `"Orc Lair {index+1}"`, difficulty, roles, objective.
6. Store in `GameSession.DungeonScenarios[dungeonIndex]`.

This orchestration logic should live in a new **`DungeonScenarioBuilder`** class in `CoreGameEngine/Dungeon/` to keep `SphereDungeonGenerator` focused on geometry.

#### [x] Step 10.3: New class `DungeonScenarioBuilder`
**File:** `CoreGameEngine/Dungeon/DungeonScenarioBuilder.cs` (new)

```csharp
public static class DungeonScenarioBuilder
{
    public static Dictionary<int, DungeonScenario> BuildScenarios(
        SphereDungeonLayout layout,
        int seed)
}
```

Called after generation, before the `GameSession` is made available. Returns one `DungeonScenario` per `DungeonIndex`.

---

### Phase 11 — GraphicsEngine: Dungeon Info HUD

#### [x] Step 11.1: Add HUD panel to `DungeonGameScene`
**File:** `GraphicsEngine/Scenes/DungeonGameScene.cs` (modify)

In the HUD setup method, add a new `Table` anchored to the top-centre of the screen:

- **Background:** 50% transparent black (`Color(0, 0, 0, 128)`).
- **Border:** Green outline (1–2px).
- **Title:** `"Dungeon Info"` label (medium font, white or green).
- **Content lines:**
  - `"Theme: Orc Lair"`
  - `"Difficulty: {n}"`
  - `"Objective: {objectiveText}"`
  - `"Status: {NotStarted | In Progress | Completed}"`

The panel reads from `GameSession.DungeonScenarios` to get the relevant scenario for the player's current dungeon. The current dungeon index can be resolved from the player's position.

#### [x] Step 11.2: Dynamic state update
In the scene's `Update` loop, refresh the objective status label each frame (or when the scenario raises a state change). When completed, change the status text colour to green.

---

### Phase 12 — GraphicsEngine: Completion Overlay

#### [x] Step 12.1: Add completion overlay to `DungeonGameScene`
**File:** `GraphicsEngine/Scenes/DungeonGameScene.cs` (modify)

New fields:
```csharp
private float _completionOverlayTimer = -1f;
private const float CompletionOverlayDuration = 5f;
```

When `MonsterService.DungeonObjectiveCompleted` fires:
1. Set `_completionOverlayTimer = CompletionOverlayDuration`.

In the render method:
1. If `_completionOverlayTimer > 0`, draw `"Dungeon Completed!"` centred on screen in large green font.
2. During the last 1–2 seconds, linearly fade alpha from 255 to 0.
3. Decrement timer by `deltaTime` each frame.

---

### Phase 13 — Boss Visual Size (Species-Based)

No dedicated sprite scaling step is needed. The boss is physically larger because:

1. The `orc_boss` species has larger body part slot dimensions (25%+ larger than normal orc).
2. The body generation system (`SpeciesBodyGenerator`) produces genuinely larger body parts.
3. The rendering system already renders body parts at their actual dimensions.
4. Collision radius is derived from actual body size (Step 6.1b).

The boss appears larger naturally — no artificial sprite multiplier required.

---

### Phase 14 — Objective Activation on Dungeon Entry

#### [x] Step 14.1: Activate objective for the entered dungeon only
**File:** `GraphicsEngine/Scenes/DungeonGameScene.cs` (modify)

When the player enters a specific dungeon (resolved by their position/dungeon index), activate **only that dungeon's** scenario:

1. Resolve which `DungeonIndex` the player is in (from their spawn position or surface entry).
2. Look up `GameSession.DungeonScenarios[dungeonIndex]`.
3. Call `scenario.Objective.Activate()` to move from `NotStarted` ? `InProgress`.
4. Other dungeons in the same celestial body remain `NotStarted` until the player enters them.

---

### Phase 15 — Boss Spawn on Level Entry

#### [x] Step 15.1: Trigger boss spawn when player enters boss room level
**File:** `GraphicsEngine/Scenes/DungeonGameScene.cs` (modify)

The existing monster spawn logic fires when the player first enters a level (`_monstersSpawnedForLevel` flag). Extend this:

1. After normal monsters are spawned (with the boss room excluded via `excludeRoomId`), check if the current level contains a boss room for any active scenario.
2. If yes, call `MonsterService.SpawnBossForScenario()`.
3. Track that the boss has been spawned (flag on the scenario or a local set) to avoid re-spawning.

---

### Implementation Order Summary

| Order | Phase | Dependency |
|---|---|---|
| 1 | Phase 1 — Enums | None |
| 2 | Phase 2 — RoomInfo Id bridge | None |
| 3 | Phase 3 — Scenario layer models | Phase 1 |
| 4 | Phase 4 — Room role assignment | Phase 2, 3 |
| 5 | Phase 5 — Name generator | None |
| 6 | Phase 6 — Boss spawning | Phase 1, 2, 3, 5 |
| 7 | Phase 7 — Objective completion wiring | Phase 3, 6 |
| 8 | Phase 8 — Reward system | Phase 7 |
| 9 | Phase 9 — Character completion records | Phase 3 |
| 10 | Phase 10 — Session integration & scenario builder | Phase 4, 5 |
| 11 | Phase 11 — HUD panel | Phase 10 |
| 12 | Phase 12 — Completion overlay | Phase 7, 11 |
| 13 | Phase 13 — Boss visual size (species-based, no code needed) | Phase 6 |
| 14 | Phase 14 — Objective activation (per-dungeon) | Phase 10, 11 |
| 15 | Phase 15 — Boss spawn on level entry | Phase 6, 10 |

### Files Changed/Created Summary

**New files (Core — 10 files):**
1. `CoreGameEngine/Dungeon/DungeonTheme.cs`
2. `CoreGameEngine/Dungeon/ObjectiveType.cs`
3. `CoreGameEngine/Dungeon/ObjectiveState.cs`
4. `CoreGameEngine/Dungeon/DungeonObjective.cs`
5. `CoreGameEngine/Dungeon/DungeonScenario.cs`
6. `CoreGameEngine/Dungeon/DungeonCompletionRecord.cs`
7. `CoreGameEngine/Dungeon/RoomRoleAssigner.cs`
8. `CoreGameEngine/Dungeon/DungeonScenarioBuilder.cs`
9. `CoreGameEngine/Dungeon/IngotRewardGenerator.cs`
10. `CoreGameEngine/Monsters/MonsterTier.cs`
11. `CoreGameEngine/Monsters/OrcNameGenerator.cs`

**Modified files (Core — 6 files):**
1. `CoreGameEngine/Storage/DungeonGen/Models/SphereDungeonLayout.cs` — add Id to RoomInfo
2. `CoreGameEngine/Storage/DungeonGen/DungeonLevelGenerator.cs` — pass Id to RoomInfo
3. `CoreGameEngine/Monsters/MonsterInstance.cs` — add MonsterTier property
4. `CoreGameEngine/Monsters/MonsterSpawner.cs` — SpawnBoss method, excludeRoomId, unique names
5. `CoreGameEngine/Monsters/MonsterService.cs` — boss orchestration, death wiring, event, rewards
6. `CoreGameEngine/Models/Character.cs` — CompletedDungeons list
7. `CoreGameEngine/Gameplay/GameSession.cs` — DungeonScenarios dictionary
8. `CoreGameEngine/Items/Persistence/Dto/CharacterDto.cs` — completion record DTO
9. `CoreGameEngine/Items/Persistence/Mapping/DtoMapping_Character.cs` — mapping

**Modified files (GraphicsEngine — 1 file):**
1. `GraphicsEngine/Scenes/DungeonGameScene.cs` — HUD panel, completion overlay, per-dungeon objective activation, boss spawn trigger

---

## Section 3 — Clarified Specification

This is the fully agreed specification incorporating all clarifications from the analysis session, superseding the original `MVP_Requirements_Dungeon_Objective_Baseline.md` for implementation purposes.

---

# MVP Dungeon Objective Baseline — Clarified Specification

## 1. Purpose

The game shall support a minimum viable end-to-end dungeon objective loop so that a player can enter a dungeon, understand the dungeon's goal, complete that goal, and receive clear completion feedback.

This MVP shall establish the baseline architecture for future expansion into additional themes, room types, objective types, world objects, rewards, and dungeon progression systems.

---

## 2. MVP Goal

The MVP shall deliver a single complete playable scenario with the following outcome:

- A dungeon has an identity (theme, difficulty, name).
- A dungeon has a clear objective.
- At least one room has special meaning (Boss room).
- A boss exists as the target of the objective.
- The player can complete the objective by killing the boss.
- The game recognises completion and communicates it to the player.
- A reward is granted on completion.
- The character records the completion.

---

## 3. MVP Scope

### 3.1 In Scope

- Dungeon theme assignment (Orc Lair)
- Dungeon difficulty assignment (integer 1–10)
- Dungeon naming ("Orc Lair 1", "Orc Lair 2", …)
- Room role assignment using existing `RoomType` enum (Normal, Boss)
- A single objective type (Kill Boss)
- A boss-tier monster with 3-part unique name
- Normal monsters with 1-part unique names
- Objective state tracking (NotStarted / InProgress / Completed)
- Player-facing objective display on HUD
- Dungeon completion feedback overlay
- Ingot reward from all `RefinedMetal` materials, scaled by difficulty
- Dungeon completion record on character (persisted in save game)
- Per-dungeon scenario tracking (multiple dungeons per celestial body)

### 3.2 Out of Scope

- Multiple themes
- Multiple objective types
- Room furniture population
- Containers or treasure chests
- Full loot table systems
- Puzzle systems
- Failure states beyond normal player death
- Escape/extraction gameplay after completion
- Theme-specific art or tile set changes
- Unique boss AI beyond stat/tier distinction
- Quest givers or overworld mission sourcing

---

## 4. Functional Requirements

### Phase 1 — Dungeon Identity

#### 4.1 Dungeon Theme

Each generated dungeon shall have exactly one theme. For MVP: **Orc Lair**.

The theme shall be available to: objective generation, room role assignment, monster spawning, HUD display.

#### 4.2 Dungeon Difficulty

Each generated dungeon shall have a difficulty value (integer 1–10).

Difficulty is computed as: `clamp(dungeonLevelCount / 2 + random(-1, 2), 1, 10)`.

Difficulty is separate from level depth but loosely correlated with dungeon size.

Available to: monster spawning, boss scaling, HUD display, reward scaling.

#### 4.3 Dungeon Name

Each generated dungeon shall have a name. For MVP: `"Orc Lair {DungeonIndex + 1}"`.

#### 4.4 Dungeon Scenario Identity

Each generated dungeon shall have a `DungeonScenario` object that exists separately from geometric generation data.

The scenario shall store:
- Theme (`DungeonTheme` enum)
- Difficulty (int)
- Name (string)
- Room role assignments (`Dictionary<int, RoomType>` keyed by `PlacedRoom.Id`)
- Active objective (`DungeonObjective`)
- Completion state (bool)

#### Phase 1 Success Criteria

- A generated dungeon can report its theme, difficulty, and name.
- A generated dungeon holds scenario data independently of room geometry.

---

### Phase 2 — Room Meaning

#### 4.5 Room Role Assignment

After geometric generation, the `RoomRoleAssigner` shall assign a `RoomType` to each room.

For MVP:
- **Boss** — exactly one room per dungeon
- **Normal** — all other rooms

#### 4.6 Boss Room Selection

The boss room shall be selected by choosing a random room on the deepest level of the dungeon. If the deepest level has no rooms, the system walks upward until rooms are found.

Selection uses the dungeon seed for determinism.

#### 4.7 Room Stable Identity

Each `SphereDungeonLayout.RoomInfo` shall carry an `int Id` field matching its corresponding `PlacedRoom.Id`. This identity is used by scenario, spawning, and objective systems.

#### Phase 2 Success Criteria

- Every room has a role.
- Exactly one room per dungeon is marked Boss.
- The boss room can be referenced by the objective.

---

### Phase 3 — Objective System

#### 4.8 Objective System

Each dungeon scenario has one `DungeonObjective`. For MVP, the objective type is always `KillBoss`.

#### 4.9 Objective State

The objective tracks state:
- **NotStarted** — initial state at generation
- **InProgress** — set when player enters the dungeon (DungeonGameScene starts)
- **Completed** — set when the boss is killed

#### 4.10 Objective Targeting

The objective references:
- The boss room's `PlacedRoom.Id`
- The boss monster's `EntityId` (set when the boss is spawned)

#### 4.11 Objective Display Text

Format: `"Kill {BossName} in {DungeonName}"`

Example: `"Kill Grakthar Mog Skullrender in Orc Lair 1"`

#### 4.12 One Active Objective

Each dungeon has exactly one primary objective in MVP.

#### Phase 3 Success Criteria

- A dungeon exposes an active objective with visible state and HUD-suitable text.
- The objective links to the boss room and boss monster.

---

### Phase 4 — Boss Target

#### 4.13 Monster Tier

A `MonsterTier` enum (Normal, Boss) distinguishes boss-tier monsters from normal monsters. This is distinct from `SimulationTier` (which controls CPU budget).

#### 4.14 Boss Name Generation

Boss names are 3-part names generated from three word lists of 100 entries each (first, middle, last). Example: `"Grakthar Mog Skullrender"`.

Names are unique within a dungeon run.

#### 4.15 Normal Monster Name Generation

Normal monsters receive a 1-part name from the first-name list. Names are unique within a dungeon run.

#### 4.16 Boss Spawn

The boss room shall contain exactly one boss-tier monster. The boss is spawned when the player first enters the level containing the boss room.

#### 4.17 Boss Distinction

The boss shall be meaningfully different from normal monsters by being a distinct species (`orc_boss`) with:
- `MonsterTier = Boss`
- Health: `baseHealth × 3` (240 vs 80 base, with random variation)
- Stats (STR/DEX/INT): `baseStatMax × 2` (14 vs 7)
- Body parts: 25%+ larger dimensions than normal orc (defined in species body part slots)
- Total height: 2.125–2.75m vs 1.7–2.2m
- Collision radius: derived from actual generated body size (not hardcoded)
- Unique 3-part display name

The boss is physically larger because its body parts are genuinely larger through the species system, not through sprite scaling.

#### 4.18 Non-Boss Room Exclusion

Normal spawning (`SpawnForLevel`) shall exclude the boss room via an `excludeRoomId` parameter.

#### Phase 4 Success Criteria

- Boss room always contains a boss-tier monster.
- The objective points to that boss.
- The boss is clearly stronger, larger, and named differently from normal monsters.

---

### Phase 5 — Objective Completion

#### 4.19 Completion Trigger

The objective completes when the linked boss monster (`TargetMonsterId`) transitions to `MonsterState.Dead`.

#### 4.20 Completion State Update

On boss death:
- `DungeonObjective.State` ? `Completed`
- `DungeonScenario.IsCompleted` ? `true`
- `DungeonCompletionRecord` added to the player's character

#### 4.21 Completion Feedback

A large green text `"Dungeon Completed!"` appears centred on screen for 5 seconds, then fades away over the final 1–2 seconds.

#### 4.22 Single Completion

`DungeonObjective.Complete()` is guarded — it returns `false` if already `Completed`. Subsequent boss deaths or checks do not re-trigger.

#### 4.23 Per-Dungeon Tracking

Each dungeon within a celestial body has its own scenario and completion state. Completing one dungeon does not affect others.

#### Phase 5 Success Criteria

- Killing the correct boss completes the dungeon objective.
- Completion happens only once.
- The player receives immediate confirmation.

---

### Phase 6 — Player Communication

#### 4.24 Dungeon Info HUD Panel

A rectangle at the top of the dungeon game screen:
- **Background:** 50% transparent black
- **Border:** Green outline
- **Title:** "Dungeon Info"
- **Content:**
  - Theme (e.g., "Theme: Orc Lair")
  - Difficulty (e.g., "Difficulty: 5")
  - Objective text (e.g., "Objective: Kill Grakthar Mog Skullrender in Orc Lair 1")
  - Objective status (e.g., "Status: In Progress" / "Status: Completed")

#### 4.25 Dynamic Updates

The HUD reflects real-time objective state changes. When completed, the status text turns green.

#### 4.26 Clarity Requirement

From the HUD, the player can always determine:
- What kind of dungeon they are in
- What they need to do
- Whether they have completed it

#### Phase 6 Success Criteria

- The player can always see the current objective and its status.

---

### Phase 7 — Reward Outcome

#### 4.27 Reward Generation

On completion, a reward is generated:
- **Material pool:** All materials with `MaterialCategory.RefinedMetal`
- **Material count:** `random(1, min(3, poolSize))` distinct types
- **Weight per type:** `difficulty × 1.5 × random(0.5, 1.5)` kg, minimum 1.0 kg
- **Drop location:** Boss's world position (`X`, `Y`)

Rewards are created as `ResourceChunkEntity` objects placed on the room floor.

#### 4.28 Reward Timing

The reward is generated only when `DungeonObjective.State` transitions to `Completed`. Not triggered by entering the room, damaging the boss, or any other action.

#### 4.29 Dungeon Completion Record

The player character stores a list of `DungeonCompletionRecord` entries:
- `DungeonName` (string)
- `CompletedAtUtc` (DateTime, ISO 8601)
- `Difficulty` (int)
- `BossName` (string)
- `BossStrength` (double — sum of STR + DEX + INT)

This list persists via the character save system (`CharacterDto` / `DtoMapping_Character`).

#### 4.30 Future Expandability

The reward/completion outcome is structured so future versions can expand into:
- Unlocking doors
- Unlocking furniture

These are considered in the design but not implemented for MVP.

#### Phase 7 Success Criteria

- Completing the objective produces ingot rewards at the boss's position.
- The reward is tied to objective completion only.
- The character records the completion.

---

## 5. Data / Architecture Requirements

#### 5.1 Separation of Geometry and Gameplay

Dungeon geometry (`SphereDungeonLayout`, `PlacedRoom`, etc.) remains separate from gameplay meaning (`DungeonScenario`, room roles, objectives). The scenario layer references geometry by `PlacedRoom.Id` but does not modify it.

#### 5.2 Scenario Layer

The `DungeonScenario` class represents: dungeon identity, room roles, active objective, completion state. Stored in `GameSession.DungeonScenarios` keyed by `DungeonIndex`.

#### 5.3 Stable References

Rooms and objective targets are stably referenceable via `PlacedRoom.Id` (bridged to `RoomInfo.Id`) and `EntityId` (for the boss monster).

#### 5.4 Expandability

The architecture supports future addition of: more themes, more room roles, more objective types, themed objects, loot tables, fail states, escape states, multi-stage objectives — by extending the enum values and `DungeonScenario`/`DungeonObjective` classes.

---

## 6. MVP Content

| Category | MVP Value |
|---|---|
| Themes | Orc Lair only |
| Room Roles | Normal, Boss (via existing `RoomType` enum) |
| Objective Types | Kill Boss only |
| Monster Tiers | Normal, Boss |
| Reward Materials | All `RefinedMetal` category materials |
| Boss Names | 3-part from 100×100×100 word lists |
| Monster Names | 1-part from 100-word first-name list |
| Dungeon Names | "Orc Lair {n}" |

---

## 7. Acceptance Criteria

The MVP is complete when:

1. [x] A dungeon is generated with theme "Orc Lair", a difficulty 1–10, and a name "Orc Lair N".
2. [x] Rooms are assigned gameplay roles (Normal or Boss).
3. [x] Exactly one room per dungeon is marked Boss (random room on deepest level).
4. [x] A "Kill Boss" objective is created referencing the boss room.
5. [x] A boss-tier monster with a unique 3-part name spawns in the boss room (using `orc_boss` species).
6. [x] Normal monsters have unique 1-part names.
7. [x] The boss is physically larger (25%+ body parts via species), 3× health, 2× stats. Collision scales with actual body size.
8. [x] No normal monsters spawn in the boss room.
9. [x] The HUD shows theme, difficulty, objective text, and objective status.
10. [x] Defeating the boss completes the objective (once only).
11. [x] "Dungeon Completed!" appears in large green text for 5 seconds with fade.
12. [x] Refined metal ingots drop at the boss's position, scaled by difficulty.
13. [x] A structured completion record is added to the character.
14. [x] The completion record persists in the save game.
15. [x] Multiple dungeons in one session track completion independently.

---

## 8. Post-MVP Expansion Direction

This MVP forms the foundation for:

- Additional dungeon themes
- Richer room role sets (Treasure, Puzzle, Entrance, etc.)
- Themed room content and furniture
- Boss variants and unique boss AI
- Retrieval / destroy-object / rescue objectives
- Treasure containers
- Loot scaling and full loot tables
- Extraction phases and fail states
- Dynamic dungeon reaction states
- Quest givers and overworld mission sourcing
