# Monster System – Implementation Specification

## 1. Overview

The monster system provides AI-driven hostile creatures that inhabit dungeon levels, patrol rooms, chase and attack the player, die leaving corpses, and carry randomly generated weapons built from the Parts/Items system. Monsters share the same `Character` base class and `CharacterBodyRenderer` animation system as the player, ensuring visual consistency and code reuse.

---

## 2. Class Hierarchy

### 2.1 Entity Inheritance

```
GameEntity (Id, Name, Health, MaxHealth, IsActive)
  └─ Character (Kind, BaseDamage, FacingAngle, VisionRange, VisionArcDegrees,
  │             Equipment, Inventory, MaterialBag, IDamageable)
  │    └─ MonsterInstance (SpeciesId, Config, X, Y, DepthLevel, State, Behavior,
  │                        Tier, pathfinding, swing timers)
  │
  └─ WorldObjectBase (X, Y, Z, Rotation, Scale, Width, Height, Depth,
                       CollisionRadius, IsVisible)
```

- **GameEntity** – Lean identity + gameplay base. No spatial data. Health defaults to 100f.
- **Character** – Adds combat, equipment, inventory, material bag, and `IDamageable`. Has `virtual ApplyDamage()` and `virtual IsTargetable`. Used by both player and monsters.
- **MonsterInstance** – Extends Character. Adds monster-specific spatial position (X, Y, DepthLevel), AI state, pathfinding data, and swing timers. Overrides `ApplyDamage` (sets `MonsterState.Dead`) and `IsTargetable` (checks `MonsterState.Alive`).
- **WorldObjectBase** – Extends GameEntity with full spatial/rendering properties. Intended as the common base for all objects in the world (props, tiles, etc.).

### 2.2 Shared Character Properties (inherited by MonsterInstance)

| Property | Type | Source | Description |
|---|---|---|---|
| `Kind` | `CharacterKind` | Set to `Monster` at spawn | Differentiates player vs monster |
| `Name` | `string` | From `MonsterConfig.DisplayName` | Display name for HUD/floating text |
| `Health` | `float` | From `MonsterConfig.BaseHealth` | Current HP |
| `MaxHealth` | `float` | From `MonsterConfig.BaseHealth` | Maximum HP |
| `BaseDamage` | `float` | From `MonsterConfig.BaseDamage` | Melee damage per hit |
| `VisionRange` | `float` | From `MonsterConfig.VisionRange` | Detection range in tiles |
| `VisionArcDegrees` | `float` | From `MonsterConfig.VisionArcDegrees` | Forward cone angle |
| `BodyMaterialId` | `DefinitionId` | From `MonsterConfig.BodyMaterialId` | Surface hardness lookup |
| `HealthRegenPerSecond` | `float` | From `MonsterConfig.HealthRegenPerSecond` | Passive healing rate |
| `FacingAngle` | `float` | Set at spawn (random), updated by AI | Direction monster faces (radians) |
| `Equipment` | `EquipmentSet` | Populated by weapon generator | Holds MainHand weapon reference |

---

## 3. Data-Driven Species Configuration

### 3.1 MonsterConfig (record)

Each monster species is defined by a single `MonsterConfig` record. Individual `MonsterInstance` objects reference their species config at runtime.

```
MonsterConfig(
    SpeciesId, DisplayName,
    BaseHealth, HealthRegenPerSecond,
    SpeedTilesPerSecond,
    BaseDamage, AttackCooldown, AttackRange,
    VisionRange, VisionArcDegrees,
    BodyMaterialId,
    LootMaterialId, LootCount,
    MinDepthLevel, MaxPerLevel, SpawnChance,
    SpritePrefix, DeadSpritePath
)
```

| Field | Default | Description |
|---|---|---|
| `SpeedTilesPerSecond` | 3.0 | Movement speed |
| `AttackCooldown` | 1.0s | Delay between melee attacks |
| `AttackRange` | 1.5 tiles | Melee reach (centre-to-centre) |
| `VisionRange` | 12 tiles | Sight distance |
| `VisionArcDegrees` | 120° | Forward vision cone |
| `MaxPerLevel` | 3 | Population cap per species per level |
| `SpawnChance` | 0.3 | Probability per room per spawn check |
| `SpritePrefix` | `"Sprites/Orc"` | Content path prefix for body part textures |
| `DeadSpritePath` | `"Sprites/DeadOrc"` | Corpse sprite path |

---

## 4. Spawning

### 4.1 MonsterSpawner

- Takes `IReadOnlyList<MonsterConfig>`, `IDefinitionStore`, seeded `Random`, and optional `ItemStorageService`.
- `SpawnForLevel(rooms, depthLevel, existingMonsters)`:
  1. Counts existing alive monsters per species on the level.
  2. Iterates each room × each species.
  3. Checks depth gate (`depthLevel >= config.MinDepthLevel`).
  4. Checks population cap (`currentCount < config.MaxPerLevel`).
  5. Rolls `SpawnChance` against RNG.
  6. Creates `MonsterInstance` at room centre + random offset.
  7. Populates all Character base fields from config.
  8. Calls `monster.ResolveSurfaceHardness(defs)` for material-based damage resistance.
  9. Calls `MonsterWeaponGenerator.GenerateAndEquip(monster)` to give the monster a random weapon.
  10. Returns list of newly spawned monsters.

### 4.2 MonsterInstance Field Initialisation at Spawn

```csharp
new MonsterInstance
{
    SpeciesId = config.SpeciesId,
    Config = config,
    X = room.CenterAbsX + offset,
    Y = room.CenterAbsY + offset,
    DepthLevel = depthLevel,
    FacingAngle = random(0, 2π),
    Kind = CharacterKind.Monster,
    Name = config.DisplayName,
    Health = (float)config.BaseHealth,
    MaxHealth = (float)config.BaseHealth,
    BaseDamage = (float)config.BaseDamage,
    VisionRange = config.VisionRange,
    VisionArcDegrees = config.VisionArcDegrees,
    BodyMaterialId = new DefinitionId(config.BodyMaterialId),
    HealthRegenPerSecond = config.HealthRegenPerSecond,
    State = MonsterState.Alive,
    Behavior = AiBehavior.Idle,
    Tier = SimulationTier.Dormant
};
```

---

## 5. Weapon Generation (Parts System)

### 5.1 MonsterWeaponGenerator

Generates random weapons using the full Parts/Items system (the same system used for player-crafted weapons), ensuring monsters carry visually rendered weapons.

- **Structural parts** (handle/pole): `struct_pole_short`, `struct_pole_long`, `struct_handle`
- **Finishing parts** (blade/head): `finish_blade_short`, `finish_blade_long`, `finish_axe_head`, `finish_spear_point`
- **Materials**: `mat_iron`, `mat_copper`, `mat_bronze`

#### Process:
1. Picks random structural + finishing `PartDefinition` IDs.
2. Picks a random weapon material (validates via `IDefinitionStore.TryGetMaterial`).
3. Generates random material quality (MQ: 50–100).
4. Creates `PartInstance` for the structural root part (at origin).
5. Creates `PartInstance` for the finishing part (positioned at the top of the structural part).
6. Builds an `ItemInstance` with the root part as the assembly root.
7. Connects finishing part to structural part's first `Major` anchor via `ConnectionInstance`.
8. Sets `OwnerCharacterId = monster.Id`, `LifecycleState = Finalized`.
9. Stores the `ItemInstance` in the shared `ItemStorageService`.
10. Equips the weapon in `monster.Equipment.Equip(EquipmentSlot.MainHand, weapon.ItemId)`.

---

## 6. AI System

### 6.1 MonsterAI (static class)

Stateless per-tick AI brain. Called once per alive, non-dormant monster per frame.

#### Simulation Tiers

| Tier | Distance | Behaviour |
|---|---|---|
| `Full` | ≤ 20 tiles | Full AI, animation, pathfinding |
| `Reduced` | ≤ 50 tiles | Half-speed movement, normal AI |
| `Dormant` | > 50 tiles or different level | No updates |

#### AI Behaviour States

| State | Transitions To | Description |
|---|---|---|
| `Idle` | → `Aggressive` (sees player) | Wanders randomly every 3–5 seconds |
| `Aggressive` | → `Investigating` (loses sight) | Chases player, attacks in melee range |
| `Investigating` | → `Aggressive` (re-sights) / → `Idle` (timeout 4s) | Moves to last known position |
| `Fleeing` | → `Idle` (fallback) | Not implemented in Phase 1 |

#### Per-Tick Update Flow:
1. **Tier gate** — Dormant monsters return immediately.
2. **Cooldown tick** — Decrements `AttackCooldownRemaining`.
3. **Health regen** — Applies `HealthRegenPerSecond` if below max.
4. **Vision check** — Distance + forward-arc cone test using `VisionRange` and `VisionArcDegrees`.
5. **Behaviour transitions** — State machine (Idle ↔ Aggressive ↔ Investigating).
6. **Pathfinding** — A* path recalculated every 0.5s while Aggressive/Investigating. PathIndex starts at 1 (skips starting tile).
7. **Movement** — Faces waypoint (`FacingAngle = Atan2(dy, dx)`), moves toward it at `SpeedTilesPerSecond × deltaTime`.
8. **Attack check** — If Aggressive, same depth, within `AttackRange`, and cooldown expired → returns attack intent.

### 6.2 AStarPathfinder

Grid-based A* pathfinding using `VoxelGeometryState.IsDug()` for walkability. Returns array of `(int X, int Y)` tile coordinates.

### 6.3 Random Wander (Idle)

`TryRandomWander` picks a random adjacent dug tile (4-directional) and sets a 1-step path. PathIndex starts at 1 to skip the current position.

---

## 7. Monster Service (Orchestrator)

### 7.1 MonsterService

Top-level orchestrator managing the full monster lifecycle.

#### Update Loop (per frame):

| Phase | Description |
|---|---|
| **1. Simulation tiers** | Assigns Full/Reduced/Dormant based on distance to player |
| **2. AI update** | Calls `MonsterAI.Update()` for each alive monster |
| **3. Attack collection** | Collects monsters that want to attack this frame |
| **4. Death → corpse** | Converts dead monsters to `CorpseEntity`, removes from active list |
| **5. Corpse aging** | Increments age, removes expired corpses (MaxAge = 120s) |

#### Death → Corpse Transition:
- Creates `CorpseEntity` at the monster's death position with its facing angle.
- Copies `SpeciesId`, `DeadSpritePath`, `LootMaterialId`, `LootCount` from config.
- Removes the dead `MonsterInstance` from the active list (and associated timers).

#### Player Attack Support:
- `TryAttackNearest(playerX, playerY, depthLevel, damage, meleeRange)` — finds nearest alive monster within range and applies damage.

---

## 8. Rendering

### 8.1 MonsterRenderer

Renders living monsters and corpses. Uses the shared `CharacterBodyRenderer` for animated multi-part sprites and `ItemRenderer` for weapon textures.

#### Species Loading:
- `EnsureSpeciesLoaded(config, loadTexture)` — creates a `CharacterBodyRenderer` per species, loading body part textures from `config.SpritePrefix` (HeadAndShoulders, FrontLeftArm, FrontRightArm, FrontLeftFoot, FrontRightFoot, RearLeftFoot, RearRightFoot).

#### Walk Cycle:
- `Update(deltaTime, monsters)` — tracks which species have moving monsters (any monster with an active path) and advances the walk animation for those species.

#### Monster Drawing:
1. Computes weapon swing rotation from `SwingTimer / SwingDuration`.
2. Resolves weapon texture from Equipment → ItemStorageService → ItemRenderer (cached by monster Id).
3. Calls `CharacterBodyRenderer.Draw()` with `monster.FacingAngle`, weapon texture, and swing rotation.
4. Draws health bar above the monster (always visible, green→yellow→red gradient).

#### Corpse Drawing:
- Uses species dead sprite with facing angle rotation.
- Fades out during final 25% of `MaxAge`.

#### Weapon Texture Rendering:
- `GetOrRenderMonsterWeapon()` — looks up `Equipment.GetSlot(MainHand)` → `ItemStorageService.GetItem()` → `ItemRenderer.RenderItem()`.
- Cached as `RenderTarget2D` per monster `EntityId`.

### 8.2 CharacterBodyRenderer (Shared)

The same renderer used for the player character. Renders a top-down multi-part animated sprite:
- Body parts: HeadAndShoulders, FrontLeftArm, FrontRightArm, FrontLeftFoot, FrontRightFoot, RearLeftFoot, RearRightFoot.
- Walk cycle: Sine-wave-driven arm swing, foot stride, body twist.
- **Always faces forward; the whole assembly rotates to match the `facingAngle`.**
- Weapon attaches to left arm with swing animation.

---

## 9. DungeonGameScene Integration

### 9.1 Initialisation
- `MonsterService` receives `IReadOnlyList<MonsterConfig>`, `IDefinitionStore`, seed, and `ItemStorageService` from `CharacterService.ItemStorage`.
- `MonsterRenderer.Init()` receives the pixel texture, `IDefinitionStore`, and `ItemStorageService`.

### 9.2 Per-Frame Update
- Calls `MonsterService.Update(playerX, playerY, depthLevel, deltaTime, geometry, absZ)`.
- Applies returned attack intents to the player's health.
- Updates monster swing timers.
- Calls `MonsterRenderer.Update(deltaTime, monsters)` for walk animation.

### 9.3 Rendering
- Draws corpses first (below living monsters).
- Draws living monsters with `MonsterRenderer.DrawMonster()`.
- Converts absolute monster positions to segment-local screen positions.

### 9.4 Player Attack
- `TryPlayerAttackMonster()` calls `MonsterService.TryAttackNearest()` using the player's `BaseDamage`.
- Displays floating hit text on successful hit.

---

## 10. Corpse System

### 10.1 CorpseEntity

Lightweight entity left behind when a monster dies.

| Field | Description |
|---|---|
| `SpeciesId` | For sprite lookup |
| `DeadSpritePath` | Content path to dead sprite |
| `LootMaterialId` | Material dropped when corpse is destroyed |
| `LootCount` | Number of loot items |
| `FacingAngle` | Preserved from moment of death |
| `Age` / `MaxAge` | Auto-removal timer (120s default) |
| `Health` / `MaxHealthValue` | Corpse can be hit/destroyed (50 HP, soft organic matter) |

### 10.2 Lifecycle
1. Monster dies → `MonsterService` creates `CorpseEntity` at death position.
2. Corpse renders with facing angle, fades over time.
3. Corpse can be attacked (IDamageable, `DamageableKind.WorldEntity`).
4. When destroyed or MaxAge reached → removed from world.

---

## 11. Known Issues & Planned Improvements

### 11.1 WorldEntity Duplication (Architectural Debt)

**Issue**: `WorldEntity` (in `Monsters/WorldEntity.cs`) was created as a separate base class with `Id`, `X`, `Y`, `DepthLevel`, `IsActive`, and `IDamageable`. This duplicates properties already available through the existing `GameEntity` → `WorldObjectBase` hierarchy.

**Original Intent**: `WorldObjectBase` was designed to be the common base for every object in the world (XYZ position, rotation, scale, collision, visibility). `WorldEntity` was an oversight that created a parallel hierarchy.

**Resolution Required**: `CorpseEntity` should be migrated to use `WorldObjectBase` (or a lightweight subclass of it) rather than the separate `WorldEntity` base. Common spatial properties (X, Y, Z) belong in `WorldObjectBase`; character/combat-specific properties (equipment, inventory) belong in `Character`. The key design question is: what is common to *everything* in the world (XYZ position, visibility) vs what is specific to characters/monsters (health, equipment, AI).

### 11.2 Monster Movement — Sidestepping Only

**Issue**: Monsters currently appear to only sidestep rather than walking forward and turning like the player does. The AI correctly sets `FacingAngle = Atan2(dy, dx)` toward waypoints, and `CharacterBodyRenderer` correctly rotates the assembly based on `facingAngle`, but the visual result is not matching the player's forward-walk-and-turn behaviour.

**Expected Behaviour**: Monsters should walk forward toward their destination and turn to face their direction of travel, identical to how the player character moves. Sidestepping may be revisited as an optional behaviour later.

### 11.3 Missing Starting Materials

**Issue**: After the monster system update, characters no longer appear to have their default starting materials when entering the crafting/item creation screen. `SeedStartingMaterials()` is only called once during `CreateCharacterAsync()` for new characters and checks `MaterialBag.Count > 0` before seeding. For existing characters, materials are restored from persistence via `DtoMapping_Character.ToDomain()`.

**Investigation Points**: The shared `ItemStorageService` (now used by both player items and monster weapons) or changes to the persistence/loading flow may be interfering with the character's material bag restoration.

---

## 12. File Inventory

| File | Project | Purpose |
|---|---|---|
| `Monsters/MonsterConfig.cs` | CoreGameEngine | Species definition record |
| `Monsters/MonsterInstance.cs` | CoreGameEngine | Individual monster runtime state (extends Character) |
| `Monsters/MonsterState.cs` | CoreGameEngine | `MonsterState` and `AiBehavior` enums (in MonsterInstance.cs) |
| `Monsters/MonsterAI.cs` | CoreGameEngine | Static per-tick AI brain |
| `Monsters/MonsterSpawner.cs` | CoreGameEngine | Depth-gated, capped spawning |
| `Monsters/MonsterService.cs` | CoreGameEngine | Top-level orchestrator |
| `Monsters/MonsterWeaponGenerator.cs` | CoreGameEngine | Random weapon generation via Parts system |
| `Monsters/WorldEntity.cs` | CoreGameEngine | CorpseEntity base (to be migrated — see §11.1) |
| `Pathfinding/AStarPathfinder.cs` | CoreGameEngine | Grid-based A* pathfinding |
| `Rendering/MonsterRenderer.cs` | GraphicsEngine | Monster + corpse rendering |
| `Rendering/CharacterBodyRenderer.cs` | GraphicsEngine | Shared animated multi-part sprite renderer |
| `Scenes/DungeonGameScene.cs` | GraphicsEngine | Scene integration (update, draw, combat) |
