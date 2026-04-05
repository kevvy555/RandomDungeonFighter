# Dungeon Objectives — Gap Analysis

**Date:** 2025-07-14  
**Branch:** ImplementCrafting  
**Purpose:** Design analysis of what is missing to support themed dungeons, room types, and a player-facing objective/goal system.

---

## Current State Summary

| System | What Exists |
|--------|------------|
| **Dungeon Generation** | Rooms, corridors, junctions, doors, stairs, multiple depth levels, multiple dungeons per celestial body — all procedurally generated and deterministic via `SphereDungeonGenerator` |
| **RoomInfo** | Position, size, shape, level index, dungeon index — **no type, purpose, or theme** |
| **Monster Spawning** | Budget-based system with species configs, depth scaling, per-room/corridor allocation — **all rooms treated identically** |
| **Combat** | Full weapon swing pipeline, stamina, damage, weapon degradation |
| **Items / Crafting** | Part-based weapon construction, material system, inventory, equipment — **no treasure chests, containers, or furniture** |
| **Character** | Health, stamina, lifeforce, inventory, equipment, permadeath |
| **Objective / Goal System** | **Does not exist** — no quest, objective tracker, win condition, or dungeon completion concept |

---

## What You Currently Have vs. What You Need

### What You Currently Have
- `SphereDungeonLayout` records rooms as pure geometry (`RoomInfo`: position, size, shape, level, dungeon index).
- Monster spawning treats all rooms the same — budget is distributed uniformly across rooms and corridors on a level.
- Only one confirmed species in use (Orc). No monster tiers (boss vs. minion vs. elite).
- `WorldObject` hierarchy covers Items and Materials but has no placeable environmental objects (furniture, containers).
- The HUD shows health/stamina/weapon state but has no objective display.
- Generation is configured through `SessionConfig` / `GenerationController` — no theme or difficulty concept exists there.

---

## Missing Features — By Area

### 1. Dungeon Theme / Identity
There is no concept of a dungeon having a theme or identity. Currently a dungeon is purely geometric.

**What is needed:**
- A `DungeonTheme` concept (e.g., Orc Lair, Forgotten Tomb, Bandit Hideout, Undead Crypt) that acts as a top-level filter on everything below.
- A **difficulty rating** per dungeon — randomly assigned or player-selected — separate from depth scaling. This is the overall difficulty modifier.
- Theme constraints: which monster species are eligible, which room types are valid, what furniture/objects can appear, which visual tile texture set to use, and which objective types are compatible.
- Theme and difficulty would be set during the generation configuration phase (`DungeonGenerationScene` / `SessionConfig`) and stored in `SphereDungeonLayout` or a companion record.

---

### 2. Room Types / Room Templates
`RoomInfo` currently carries shape and size but no **purpose or role**.

**What is needed:**
- A `RoomType` (or `RoomRole`) concept: Boss Room, Barracks, Kitchen, Treasury, Armoury, Library, Prison, Entrance Hall, Guard Post, Shrine, Storage, etc.
- **Room templates** that define constraints per room type — not exact layouts, but rules:
  - Boss Room: 1+ boss-tier monsters, 0–1 treasure container, max 2 exits, no corridor spawns.
  - Barracks: 3–8 soldier-tier monsters, weapon racks as props, no chests.
  - Treasury: 0 monsters (or 1–2 guards), 1–3 treasure chests, possibly trapped.
  - Kitchen: environmental props (cauldron, table), few or no combat encounters.
- A **room assignment phase** during generation that distributes room types across the dungeon levels:
  - Exactly 1 boss room (at or near the deepest level of the dungeon).
  - At least 1 entrance hall (level 0, near the surface entry).
  - Remaining rooms randomly assigned from the theme's allowed room type pool.
- `RoomInfo` would need a `RoomType` field added to carry this assignment forward to the spawning and content population systems.

---

### 3. Boss Monsters / Monster Tiers
The current system has no concept of monster tiers. Depth scaling applies uniformly to all monsters on a level.

**What is needed:**
- A **monster tier system** on `MonsterConfig`: Minion, Soldier, Elite, Boss (or equivalent).
- Tiers apply stat multipliers beyond the existing depth scaling — a Boss at depth 3 is substantially harder than a Soldier at depth 3.
- Boss monsters should have distinct AI behaviour differences (e.g., won't flee, has an enrage state, has a larger aggro range).
- The dungeon theme defines which species serve as bosses vs. regular monsters in that dungeon context.
- `MonsterSpawner` would need to respect room type when selecting species and tier — a Boss Room always spawns at least one boss-tier monster.
- `SpawnChance` on `MonsterConfig` is currently unused in `PickSpecies` — this is a related open question that should be resolved as part of tier implementation.

---

### 4. Dungeon Objectives / Win Conditions
This is the core missing piece. No objective or goal system exists anywhere in the engine.

**What is needed:**
- An **`Objective`** data model — describes what the player must accomplish to complete the dungeon.
- **Objective types** (examples, not exhaustive):
  - Kill the Boss (requires boss room + boss monster + death detection).
  - Retrieve an Item (places a specific item in a treasure chest in a designated room; player must pick it up and reach the exit).
  - Clear All Rooms (all monsters on all levels killed).
  - Reach the Deepest Level (reach the bottom-most dungeon level).
  - Survive and Escape (reach the surface entry after completing some sub-condition).
  - Destroy a Structure (destroy a specific world object placed in a room).
- Objectives must be **theme-compatible** — an Orc Lair might have "Kill the Orc Chieftain"; a Forgotten Tomb might have "Retrieve the Ancient Relic".
- **Objective state tracking** per session: Not Started → In Progress → Completed / Failed. This state lives on the game session (`GameSessionController`).
- A **completion trigger system** — the game session monitors kill events, pickup events, and position events to update objective state.
- A **completion/reward flow** — what happens when the objective is achieved: reward loot, unlock exit, return-to-surface prompt, end-of-dungeon summary screen.

---

### 5. World Objects / Furniture / Containers
The `WorldObject` hierarchy covers Items and Materials but has no placeable environmental objects.

**What is needed:**
- **Furniture / Props** — tables, chairs, beds, weapon racks, bookshelves, forges, cauldrons, barrels. These are decorative or thematic objects that signal room purpose.
- **Containers** — treasure chests, crates, urns — interactable objects that hold loot (items or materials). Open on interaction, yield contents to inventory.
- **Special / Objective Objects** — altars, relics, levers, dungeon seals — objects placed by the objective system into specific rooms, not the general content population system.
- All of these need a **placement system** analogous to `MonsterSpawner` — a content population phase that reads room type + theme and places the appropriate objects at valid tile positions.
- `DungeonGameScene` currently handles `DroppedPart` and `DroppedItem` as world-space objects; the container and furniture system would need to integrate with the same rendering and interaction pipeline.

---

### 6. Difficulty System
Depth scaling exists but there is no overarching dungeon difficulty modifier.

**What is needed:**
- A **dungeon difficulty rating** (e.g., 1–5 or Easy / Normal / Hard / Deadly) assigned randomly at generation time or chosen by the player on the `DungeonGenerationScene`.
- Difficulty acts as a multiplier on: monster budget, monster stat scaling factors, loot quality, boss tier selection, and trap frequency.
- Difficulty interacts with depth: a Hard dungeon at depth 5 should be meaningfully harder than an Easy dungeon at depth 10.
- Stored in `SessionConfig` / `SphereDungeonLayout` and threaded through to `MonsterSpawner`, room template selection, and loot table resolution.

---

### 7. Loot Tables / Reward Scaling
Monsters currently drop a fixed `LootMaterialId` with `LootCount = 1`. This is too flat for themed objectives to feel rewarding.

**What is needed:**
- **Loot tables** keyed by room type, dungeon theme, and difficulty — boss rooms drop better gear than barracks; a Forgotten Tomb drops different materials than an Orc Lair.
- **Treasure chest loot** — distinct from monster drop loot, scaled by depth + difficulty, seeded deterministically.
- **Objective completion rewards** — a separate, higher-quality loot package awarded on objective completion, distinct from room-by-room loot.
- The existing `LootMaterialId` / `LootCount` on `MonsterConfig` would be replaced or supplemented by a table reference.

---

### 8. HUD / Player Communication
The current HUD shows health, stamina, lifeforce, and weapon state. No dungeon-level information is surfaced to the player.

**What is needed:**
- An **objective display** — what the player is trying to achieve, and current progress (e.g., "Kill the Orc Chieftain — 0 / 1").
- A **dungeon info strip** — dungeon name, theme name, current depth, difficulty rating.
- **Sub-objective / discovery indicators** — optional display of room cleared status, special room locations on a mini-map (if one is added later).
- **Completion feedback** — clear visual and text notification when the objective is met, transitioning to the completion/reward flow.

---

## Suggested Priority Order

| Priority | Feature | Rationale |
|----------|---------|-----------|
| 1 | **Dungeon Theme** | Foundation — everything else is constrained by it |
| 2 | **Room Types + Templates** | Gives rooms purpose; enables targeted content placement; requires only a `RoomType` field on `RoomInfo` + a classification pass |
| 3 | **Objective System (data model + state tracking)** | The actual goal — defines what winning means |
| 4 | **Boss Monster Tier** | Required by the most natural objective type ("kill the boss"); builds on existing `MonsterConfig` |
| 5 | **Containers / Treasure Chests** | Required for "retrieve item" objectives and room furnishing |
| 6 | **Difficulty System** | Enriches replayability; primarily a multiplier on the existing budget + stat scaling system |
| 7 | **Loot Tables** | Makes objectives and room clearing feel rewarding beyond raw survival |
| 8 | **HUD Objective Tracking** | Player-facing communication of all of the above; needed last but blocks end-to-end testing |

---

## Key Design Decision: Generation Pipeline Integration

The existing generation pipeline is **geometry-first**:

```
1. Compute segments
2. Place rooms (SphereDungeonGenerator / DungeonLevelGenerator)
3. Connect corridors
4. Place junctions and doors
5. Place stairs
6. Spawn monsters (MonsterSpawner)
```

The theme and room-type system should insert a new **"room classification + content population"** phase between geometry generation and monster spawning:

```
1. Compute segments
2. Place rooms
3. Connect corridors
4. Place junctions and doors
5. Place stairs
→ NEW: Classify rooms (assign RoomType from theme's allowed pool, respecting mandatory types)
→ NEW: Populate room content (furniture, containers, objective objects — per room template)
6. Spawn monsters (MonsterSpawner — now reads RoomType to select species and tier)
→ NEW: Assign objective (from theme's compatible objective types)
```

This keeps the random geometry intact and layers meaning on top of it, which aligns with the design principle that templates guide *what types of things* can appear, not exactly what is there.

---

## Cross-References

- `SphereDungeonLayout.cs` — `RoomInfo` needs `RoomType` field
- `MonsterSpawner.cs` — needs to consume room type for species/tier selection
- `SessionConfig.cs` — needs dungeon theme and difficulty fields
- `GameSessionController.cs` — needs objective state tracking
- `DungeonGameScene.cs` — needs objective HUD and completion flow
- `GenerationController.cs` / `DungeonGenerationScene.cs` — needs theme/difficulty UI inputs
- docs/spec/Location/Area/Site/Dungeon/DungeonGeneration.md — generation mechanics
- docs/spec/Actor/Agent/Spawning/Spawning.md — spawner to be extended for tiers and room type awareness
- docs/spec/Actor/Agent/AgentTypes/AgentTypes.md — `MonsterConfig` needs tier field
- docs/spec/GameFlow/DungeonGame/DungeonGame.md — HUD to be extended for objective display
