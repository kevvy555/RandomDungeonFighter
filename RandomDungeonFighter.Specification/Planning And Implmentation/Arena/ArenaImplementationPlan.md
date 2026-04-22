# Arena Combat Testing System - Implementation Plan

## Overview

A standalone combat testing arena accessible from the main menu. Players configure a temporary character and one or more monsters, then fight in a single room with full rendering and combat pipeline. Fight results are logged as JSON for analysis.

---

## Phase Tracking

| Phase | Step | Description | Status |
|---|---|---|---|
| 1 | Step 1 | Create `ArenaConfig` record | ✅ COMPLETE |
| 2 | Step 2 | Create `CombatLogEntry` model | ✅ COMPLETE |
| 2 | Step 3 | Create `CombatLogger` service | ✅ COMPLETE |
| 2 | Step 4 | Add `CombatResolved` event to `CombatService` | ✅ COMPLETE |
| 3 | Step 5 | Create `ArenaCharacterFactory` | ✅ COMPLETE |
| 3 | Step 6 | Create `ArenaSessionBuilder` | ✅ COMPLETE |
| 4 | Step 7 | Create `ArenaSetupScene` | ✅ COMPLETE |
| 5 | Step 8 | Create `DungeonGameScene.Arena.cs` partial class | ✅ COMPLETE |
| 5 | Step 9 | Add `IsArenaMode` guards to `DungeonGameScene.cs` | ✅ COMPLETE |
| 6 | Step 10 | Add "Arena" button to `MainMenuScene` | ✅ COMPLETE |
| 6 | Step 11 | Add arena navigation to `Game1.cs` | ✅ COMPLETE |

---

## Design Decisions

| Decision | Choice | Rationale |
|---|---|---|
| Scene approach | Option B - reuse `DungeonGameScene` with `IsArenaMode` flag | Full rendering + combat parity with gameplay; no code duplication for combat/rendering |
| Arena setup | Separate `ArenaSetupScene` (not a tab on dungeon gen) | Cleaner separation, own entry point from main menu |
| Player control | Player-controlled only (no auto-fight for MVP) | Reduces complexity; auto-fight can be added later |
| Monster count | 1-100, all share same config | Simple; per-monster config is future work |
| Stat overrides | All-equal for all monsters | Simple |
| Seed mode | Toggle: Reuse (exact replay) or Increment (+1 per fight) | Covers both debugging and statistical testing |
| Character persistence | Not registered in `CharacterService`; local to scene only | Isolated; no impact on real save data |
| Monster spawning | Bypass `MonsterSpawner` budget system; place N monsters directly | Budget logic irrelevant when count is explicit |
| Death handling | Skip `GameOverScene`; inline overlay with Fight Again / Back to Setup | Self-contained loop |
| Disabled systems | Mining, doors, inventory, crafting, save, objectives, dungeon browser, stair/level/surface/space navigation | Only combat-relevant systems active |
| Combat logging | Event on `CombatService`; `CombatLogger` subscribes; JSON output | Decoupled; no impact on existing callers |
| Log format | JSON with `ArenaConfig` header + entries + outcome | Self-describing files |
| Log location | `{LocalApplicationData}/RDF/ArenaLogs/` | Follows existing `DesktopStorageClient` pattern |
| File organisation | Arena files in `Scenes/Arena/` subfolder (GraphicsEngine) and `Arena/` folder (Core) | Keeps arena code grouped |
| Monster-vs-Monster | Not in MVP; AI is hardcoded to single player target | Would require `MonsterAI`/`MonsterService` refactor to support arbitrary targets |

## Architecture Notes

### Monster AI Targeting (Future: Monster-vs-Monster)

The current `MonsterAI.UpdateDecisions` accepts a single `(playerX, playerY)` coordinate. All monsters chase that one position. `MonsterService.Update` passes the player position to every monster uniformly.

For monster-vs-monster to work, the AI would need:
1. A target selection system (each monster picks its nearest enemy from a target list)
2. `UpdateDecisions` to accept a target entity reference instead of fixed player coords
3. `MonsterService.Update` to resolve per-monster targets each tick
4. Faction/team tagging so monsters know who is friend vs foe

This is a meaningful refactor (~2-3 sessions) but not enormous. The state machine itself (Chase, Attack, Search, etc.) would work unchanged - only the target resolution changes. Not in scope for this plan.

### Player vs Monster (Inheritance)

`MonsterInstance` extends `Character` extends `CreatureEntity`. They share body parts, blood, combat stats, equipment, and the full damage pipeline. The only structural difference is `MonsterInstance` adds AI state machine fields and spatial position tracking (`X`, `Y`, `DepthLevel`, `DungeonIndex`).

For the arena, the player `Character` is essentially a creature with keyboard controls. No inheritance changes needed.

---

## File Plan

### New Files

| # | File | Project | Purpose |
|---|---|---|---|
| 1 | `Arena/ArenaConfig.cs` | CoreGameEngine | Sealed record with all arena configuration fields |
| 2 | `Arena/CombatLogEntry.cs` | CoreGameEngine | Structured per-hit log entry model |
| 3 | `Arena/CombatLogger.cs` | CoreGameEngine | Accumulates entries via `CombatService` event; exports JSON |
| 4 | `Arena/ArenaCharacterFactory.cs` | CoreGameEngine | Builds temporary `Character` from config (species body, stats, equipment) |
| 5 | `Arena/ArenaSessionBuilder.cs` | CoreGameEngine | Creates minimal `GameSession` with single flat room; places player + monsters |
| 6 | `Scenes/Arena/ArenaSetupScene.cs` | GraphicsEngine | Full setup UI with all config controls |
| 7 | `Scenes/Arena/DungeonGameScene.Arena.cs` | GraphicsEngine | Partial class: arena constructor, `IsArenaMode`, fight-end overlay, death intercept, combat logger wiring |

### Modified Files

| # | File | Project | Changes |
|---|---|---|---|
| 8 | `Combat/CombatService.cs` | CoreGameEngine | Add `CombatResolved` event (fires after each resolution) |
| 9 | `Scenes/MainMenuScene.cs` | GraphicsEngine | Add "Arena" button |
| 10 | `Game1.cs` | GraphicsEngine | Add `GoToArenaSetup()` and `GoToArenaFight(ArenaConfig)` methods |
| 11 | `Scenes/DungeonGameScene.cs` | GraphicsEngine | ~15-20 lines of `if (!IsArenaMode)` guards to disable non-combat systems |

---

## Implementation Steps

### Phase 1: Core - Arena Config Model

**Step 1: Create `ArenaConfig` record**

File: `CoreGameEngine/Arena/ArenaConfig.cs`

Sealed record containing:

```
Fight Settings:
  - Seed (int, default 0 = random)
  - SeedMode (enum: Reuse, Increment)
  - RoomSize (int, 10-40, default 20)

Player Setup:
  - PlayerSpeciesId (string, default "human")
  - PlayerStrength (double, 1-50, default 10)
  - PlayerDexterity (double, 1-50, default 10)
  - PlayerMaxBloodVolume (double, 50-500, default 0 = species default)
  - PlayerHealthRegen (float, 0-20, default 1)
  - PlayerStaminaMax (double, 10-500, default 100)
  - PlayerWeaponStructuralPartId (string, default "struct_handle")
  - PlayerWeaponFinishingPartId (string, default "finish_blade_short")
  - PlayerWeaponMaterial (string, default "mat_iron")
  - PlayerArmourCoveragePercent (int, 0-100, default 50)
  - PlayerArmourMaterial (string, default "mat_iron")

Monster Setup:
  - MonsterSpeciesId (string, default "orc")
  - MonsterTier (MonsterTier, default Normal)
  - MonsterSpeed (float, 0.5-10, default 3)
  - MonsterCount (int, 1-100, default 1)
  - MonsterWeaponMode (enum: Random, Specific)
  - MonsterWeaponStructuralPartId (string, default "struct_handle")
  - MonsterWeaponFinishingPartId (string, default "finish_blade_short")
  - MonsterWeaponMaterial (string, default "mat_iron")
  - MonsterArmourCoveragePercent (int, 0-100, default 50)
  - MonsterArmourMaterial (string, default "mat_iron")
  - MonsterBaseDamageOverride (double?, default null = species default)
  - MonsterAttackCooldownOverride (float?, default null = species default)
  - MonsterAttackRangeOverride (float?, default null = species default)
```

### Phase 2: Core - Combat Logging

**Step 2: Create `CombatLogEntry` model**

File: `CoreGameEngine/Arena/CombatLogEntry.cs`

Fields captured per combat resolution:
- `TimestampSeconds` (double - fight-relative time)
- `AttackerId` (string)
- `AttackerName` (string)
- `DefenderId` (string)
- `DefenderName` (string)
- `HitLocationName` (string)
- `RawDamage` (double)
- `ArmourAbsorbed` (double)
- `DamageDealt` (double)
- `WoundSeverity` (string)
- `TissueDepthReached` (string)
- `OrgansHit` (list of string)
- `InjuryEffects` (list of string)
- `BleedRateAdded` (double)
- `WasLethal` (bool)
- `WasSeverance` (bool)
- `SeveredPartName` (string, nullable)

**Step 3: Create `CombatLogger` service**

File: `CoreGameEngine/Arena/CombatLogger.cs`

- Constructor takes `CombatService` reference
- Subscribes to `CombatService.CombatResolved` event
- Maintains `List<CombatLogEntry>` and a `Stopwatch` for fight-relative timestamps
- `Start()` - clears entries, resets stopwatch
- `Stop()` - stops stopwatch
- `ExportJson(ArenaConfig config, string outcome, string outputPath)` - serializes full log:
  ```json
  {
    "config": { ... ArenaConfig ... },
    "outcome": "Victory" | "Defeat",
    "fightDurationSeconds": 12.34,
    "totalHits": 47,
    "entries": [ ... CombatLogEntry[] ... ]
  }
  ```
- Uses `System.Text.Json` with indented formatting

**Step 4: Add `CombatResolved` event to `CombatService`**

File: `CoreGameEngine/Combat/CombatService.cs`

- Add: `public event Action<DamageReport, CombatSource>? CombatResolved;`
- Fire it at the end of `ResolveCombat` (after outcome processing, before pool return)
- The event fires with a snapshot of the report data (since reports are pooled and recycled)
- Zero impact on existing callers - event is null when no subscribers

### Phase 3: Core - Arena Character & Session

**Step 5: Create `ArenaCharacterFactory`**

File: `CoreGameEngine/Arena/ArenaCharacterFactory.cs`

Responsibilities:
- Create a temporary `Character` instance (not persisted)
- Set species via `SpeciesBodyGenerator` (generates body parts, organs, blood)
- Override stats from `ArenaConfig`: Strength, Dexterity, StaminaMax, HealthRegen
- Override blood volume if `PlayerMaxBloodVolume > 0`
- Generate and equip weapon using same logic as `MonsterWeaponGenerator`
- Generate and equip armour using same logic as `MonsterArmourGenerator`
- Return the fully configured `Character`

Dependencies: `SpeciesDefinitionStore`, `IDefinitionStore`, `ItemStorageService`, `EquipService`

**Step 6: Create `ArenaSessionBuilder`**

File: `CoreGameEngine/Arena/ArenaSessionBuilder.cs`

Responsibilities:
- Create a minimal `SessionConfig` (single room, no corridors, no doors, no stairs)
- Generate a flat square room of `ArenaConfig.RoomSize` x `ArenaConfig.RoomSize` tiles
- Create a `GameSession` and set `GameSessionStore.Current`
- Place player at room centre
- Create N `MonsterInstance` entities from `ArenaConfig` monster settings:
  - Use `SpeciesBodyGenerator` for body
  - Apply stat overrides (`BaseDamageOverride`, `AttackCooldownOverride`, `AttackRangeOverride`)
  - Generate weapons (Random mode uses `MonsterWeaponGenerator`; Specific mode creates exact weapon)
  - Generate armour with coverage percentage
  - Place monsters at evenly-distributed positions around room edges
- Return list of spawned `MonsterInstance` for the scene to register with `MonsterService`

### Phase 4: GraphicsEngine - Arena Setup Scene

**Step 7: Create `ArenaSetupScene`**

File: `GraphicsEngine/Scenes/Arena/ArenaSetupScene.cs`

Layout: Single scrollable panel (full width) with sections:

**Fight Settings Section:**
- Seed: TextField (blank = random)
- Seed Mode: SelectBox (Reuse / Increment)
- Room Size: FineSlider (10-40, default 20)

**Player Setup Section:**
- Species: SelectBox (Human / Elf / Dwarf)
- Strength: FineSlider (1-50, default 10)
- Dexterity: FineSlider (1-50, default 10)
- Max Health (Blood Volume): FineSlider (50-500, default 0 = species default)
- Health Regen: FineSlider (0-20, default 1)
- Stamina: FineSlider (10-500, default 100)
- Weapon Type: SelectBox (Short Sword / Long Sword / Axe / Spear) - maps to structural+finishing IDs
- Weapon Material: SelectBox (Iron / Copper / Bronze)
- Armour Coverage: FineSlider (0-100%, default 50)
- Armour Material: SelectBox (Iron / Copper / Bronze)

**Monster Setup Section:**
- Species: SelectBox (Human / Elf / Dwarf / Orc / OrcBoss)
- Tier: SelectBox (Normal / Boss)
- Speed: FineSlider (0.5-10, default 3)
- Count: FineSlider (1-100, default 1)
- Weapon Mode: SelectBox (Random / Specific)
- Weapon Type: SelectBox (Short Sword / Long Sword / Axe / Spear) - visible when Specific
- Weapon Material: SelectBox (Iron / Copper / Bronze)
- Armour Coverage: FineSlider (0-100%, default 50)
- Armour Material: SelectBox (Iron / Copper / Bronze)
- Base Damage Override: FineSlider (1-100, default 0 = species default)
- Attack Cooldown Override: FineSlider (0.1-5.0, default 0 = species default)
- Attack Range Override: FineSlider (0.5-5.0, default 0 = species default)

**Button Bar:**
- "Back" -> return to main menu
- "Start Fight" -> build `ArenaConfig` from UI values, call `GoToArenaFight(config)`

Constructor: `ArenaSetupScene(Action onBack, Action<ArenaConfig> onStartFight)`

Follows existing UI patterns from `DungeonGenerationScene` (same font styles, AtlasTextButton, FineSlider, SelectBox, ScrollPane).

### Phase 5: GraphicsEngine - Arena Mode in DungeonGameScene

**Step 8: Create `DungeonGameScene.Arena.cs` partial class**

File: `GraphicsEngine/Scenes/Arena/DungeonGameScene.Arena.cs`

Contains:
- `bool IsArenaMode { get; private set; }`
- `ArenaConfig? ArenaConfig { get; private set; }`
- `CombatLogger? ArenaCombatLogger { get; private set; }`
- Arena-specific constructor overload:
  ```
  DungeonGameScene(ArenaConfig config, CharacterService characterService,
      MultiplayerManager multiplayer, Action backToSetup,
      Action<ArenaConfig> fightAgain, IDefinitionStore definitionStore,
      IDerivedStatsService derivedStatsService, GameSettings? audioSettings)
  ```
  - Sets `IsArenaMode = true`
  - Stores the `ArenaConfig`
  - Stores `backToSetup` and `fightAgain` callbacks
  - Uses `ArenaCharacterFactory` to create temp character (stored locally, not in CharacterService)
  - Uses `ArenaSessionBuilder` to create the room + session
  - Wires `CombatLogger` to `CombatService.CombatResolved`
  - Starts the logger
- `CheckArenaFightEnd()` - called each frame in Update:
  - If player is dead -> show Defeat overlay, stop logger, export JSON
  - If all monsters are dead -> show Victory overlay, stop logger, export JSON
- Arena overlay UI (Victory/Defeat text + buttons):
  - "Fight Again" -> calls `fightAgain(config)` (with seed potentially incremented)
  - "Back to Setup" -> calls `backToSetup()`
- `SetupArenaHud()` - simplified HUD: health bar, stamina bar, monster count only
- Overrides/intercepts for arena death handling (prevent `GameOverScene` transition)

**Step 9: Add `IsArenaMode` guards to `DungeonGameScene.cs`**

Surgical changes (~15-20 lines) in existing methods:

| Method | Guard | What it skips |
|---|---|---|
| `Update()` | `if (!IsArenaMode)` | Mining handler processing, door interaction |
| `Update()` | `if (IsArenaMode)` | Call `CheckArenaFightEnd()` each frame |
| `ProcessInventoryAndMenuKeys()` | `if (!IsArenaMode)` | Crafting (O key), Save (Escape key) |
| `ProcessMovementInput()` | `if (!IsArenaMode)` | Stair/surface/space Z-level navigation |
| `UpdateMonsters()` | `if (!IsArenaMode)` | Dungeon scenario/objective activation, boss spawning, level-based spawn logic, key spawning |
| `UpdateMonsters()` - death path | `if (IsArenaMode)` | Skip `GameOverScene`, call arena death handler instead |
| `SetupHud()` | `if (!IsArenaMode)` | Objectives panel, dungeon browser, dungeon info, leave-dungeon popup, back/crafting/save buttons |

### Phase 6: GraphicsEngine - Wiring

**Step 10: Add "Arena" button to `MainMenuScene`**

File: `GraphicsEngine/Scenes/MainMenuScene.cs`

- Add `Action _openArena` parameter to constructor
- Add "Arena" button between "New Multiplayer Game" and "Create/Select Character"
- Button click invokes `_openArena()`

**Step 11: Add arena navigation to `Game1.cs`**

File: `GraphicsEngine/Game1.cs`

- Add `GoToArenaSetup()` method:
  ```
  Scene = new ArenaSetupScene(
      onBack: GoToMainMenu,
      onStartFight: GoToArenaFight);
  ```
- Add `GoToArenaFight(ArenaConfig config)` method:
  - Ensures `ItemStorageService` is loaded
  - Creates `DungeonGameScene` using the arena constructor overload
  - Sets `Scene` to the new arena scene
- Update `GoToMainMenu()` to pass `openArena: GoToArenaSetup` to `MainMenuScene`

---

## Testing Strategy

### Manual Testing Checklist

1. **Main menu** - Arena button appears, navigates to setup scene
2. **Setup scene** - All sliders/dropdowns functional, values within range
3. **Start fight** - Room generates correctly, player spawns at centre, monsters spawn at edges
4. **Combat** - Full damage pipeline works identically to dungeon gameplay
5. **Player death** - Defeat overlay shows, no `GameOverScene`, no character persistence
6. **All monsters killed** - Victory overlay shows
7. **Fight Again (Reuse)** - Same seed produces identical fight
8. **Fight Again (Increment)** - Seed +1, different RNG outcomes
9. **Back to Setup** - Returns to setup scene with previous config preserved
10. **Combat log** - JSON file created in `ArenaLogs/` with correct structure
11. **100 monsters** - Performance acceptable in 40x40 room
12. **Stat overrides** - Monster damage/cooldown/range overrides work correctly
13. **Species variation** - Each species produces correct body plan and combat profile
14. **Normal dungeon** - All existing dungeon gameplay unaffected (mining, doors, objectives, etc.)
15. **Back to menu** - Clean navigation back to main menu from both setup and fight

---

## Future Enhancements (Not in Scope)

- **Auto-fight mode** - Player character uses AI for hands-off statistical testing
- **Monster-vs-Monster mode** - Requires AI refactor to support arbitrary targets
- **Room themes** - Pillars, furniture, obstacles for tactical variety
- **Arena presets** - Save/load arena configurations (like dungeon generation presets)
- **Batch mode** - Run N fights automatically and aggregate results
- **Live stat overlay** - Real-time DPS, hits/miss ratio during fight
- **Equipment browser** - Browse all weapon/armour combinations from the setup screen
- **Per-monster config** - Individual species/stats when count > 1
