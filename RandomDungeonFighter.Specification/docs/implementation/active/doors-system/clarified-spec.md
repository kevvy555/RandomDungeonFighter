# Interactive Doors System - Clarified Spec

**Status:** Draft
**Source Spec:** docs/implementation/InitialSpecDocuments/Doors.md
**Created:** 2026-04-01
**Approved:** _pending_

## Source of Truth Declaration

### Master Specs in Scope
- `docs/spec/Location/Area/Site/Dungeon/DungeonGeneration.md` - Door placement during generation (DoorInfo record)
- `docs/spec/WorldObject/Item/ItemStructure/ItemStructure.md` - Item/Part system for key items
- `docs/spec/WorldObject/Material/MaterialProperties/MaterialProperties.md` - Material durability for door materials

### Code Scope
- **Projects:** RandomDungeonFighter.CoreGameEngine, RandomDungeonFighter.GraphicsEngine
- **Files (create):**
  - `CoreGameEngine/Doors/DoorInstance.cs` - Door model class
  - `CoreGameEngine/Doors/DoorManager.cs` - Door state management service
  - `CoreGameEngine/Doors/DoorSwingCalculator.cs` - Swing arc geometry and blocked-tile computation
  - `CoreGameEngine/Doors/DoorMaterialConfig.cs` - Material configuration per depth
- **Files (modify):**
  - `CoreGameEngine/Spatial/CelestialBodyState.cs` - Add DoorManager ownership
  - `CoreGameEngine/Spatial/VoxelStructureState.cs` - Expose door positions for migration
  - `CoreGameEngine/Monsters/MonsterAI.cs` - LOS blocking, door interaction in Chase/Search
  - `CoreGameEngine/Pathfinding/AStarPathfinder.cs` - Door-aware walkability
  - `CoreGameEngine/Spatial/SegmentWorld.cs` - Closed-door collision blocking
  - `CoreGameEngine/Gameplay/GameSessionController.cs` - Door interaction logic, ApplyZSlice changes
  - `CoreGameEngine/Gameplay/CharacterMovement.cs` - Door collision-push detection
  - `CoreGameEngine/Storage/DungeonGen/DungeonLevelGenerator.cs` - Populate DoorInstance objects, level-wide rolls
  - `CoreGameEngine/Storage/DungeonGen/Models/SphereDungeonLayout.cs` - Extended DoorInfo
  - `CoreGameEngine/Combat/DamageModels.cs` - No changes needed (WorldEntity already exists)
  - `GraphicsEngine/Scenes/DungeonGameScene.cs` - Door rendering with rotation, click interaction

### Out of Scope
- Nez-master project (per copilot-instructions.md)
- RandomDungeonFighter.Desktop project (per copilot-instructions.md)
- Treasure chest implementation (referenced but not part of this feature)
- Full key item definition/crafting integration (keys will be created as ItemInstances but full definition authoring is deferred)

---

## Overview

Doors are independent interactive world objects placed at doorways in generated dungeons. They exist as persistent stateful entities with open/closed/locked/unlocked states, material-based durability, smooth swing animation, collision blocking, line-of-sight blocking, and interaction from both players and monsters. Doors implement `IDamageable` and integrate with the existing combat resolution pipeline.

---

## Core Concepts

### Door Instance
A `DoorInstance` represents a single physical door leaf (panel). Each doorway contains either one door (1-2 tile width) or two doors as a symmetric double-door (3+ tile width). Doors are owned by a `DoorManager` on `CelestialBodyState`.

### Door State
Each door has an independent state machine:
- **Closed + Unlocked** (default) - Blocks movement and LOS. Can be opened by push or click.
- **Closed + Locked** - Blocks movement and LOS. Requires matching key to unlock, then can be opened.
- **Opening** (transitional) - Swinging from closed toward target angle. Swept tiles are blocked.
- **Open** - Does not block movement or LOS through the doorway. May block tiles where the door panel now rests.
- **Closing** (transitional) - Swinging from open back toward closed.
- **Destroyed** - Door is gone. Tile becomes walkable floor. Material yielded.

### Swing Arc
Doors swing up to 180 degrees around a hinge point at one edge of the door. The swing is a smooth rotation rendered each frame. During the swing, tiles within the swept arc are temporarily blocked for movement.

### Door Material
Each door has a material (wood, iron, stone, etc.) randomly selected from a configurable set based on dungeon depth. The material determines:
- **Durability** (how much damage the door can take before destruction)
- **Surface Hardness** (for IDamageable - causes weapon wear when struck)
- **Material Yield** (what the player receives when the door is destroyed)

### Per-Level Consistency
Each dungeon level has two random rolls made during generation:
1. **Hinge Side** - Whether doors hinge on the room side or corridor side of the doorway
2. **Default Swing Direction** - Whether doors swing left or right (clockwise or counterclockwise)
All single doors on a level share these properties. Double doors always swing symmetrically regardless of the level roll.

---

## Behaviour

### 1. Door Placement (During Dungeon Generation)

**1.1** When `DungeonLevelGenerator` generates a level, it makes two random rolls stored in the `DoorLevelConfig`:
  - `HingeSide`: Room or Corridor (which side of the doorway the hinge is on)
  - `SwingDirection`: Left or Right (default swing direction for single doors)

**1.2** For each door placed via `TryPlaceDoor`:
  - If doorway width is 1-2 tiles: create ONE `DoorInstance` spanning the full width
  - If doorway width is 3+ tiles: create TWO `DoorInstance` objects (double door), each spanning half the width (rounded). Left door hinges on left edge, right door on right edge. They swing symmetrically (left swings left, right swings right).

**1.3** Each `DoorInstance` receives:
  - Position (absX, absY, absZ), width, face direction
  - Hinge side and swing direction from the level config (or symmetric for double doors)
  - Material randomly selected from `DoorMaterialConfig` based on dungeon depth
  - Initial state: Closed + Unlocked (unless selected for locking)

**1.4** A configurable percentage of doors per level (`LockedDoorPercent`, default 10-30%) are randomly selected to be locked. For each locked door:
  - A unique key ID is assigned linking the key to the door
  - A key `ItemInstance` is created and placed via one of three methods (randomly chosen):
    - Placed on the floor in a random room on the SAME level
    - Added to a monster's loot table on the SAME level
    - Placed in a treasure chest on the SAME level (if treasure chests exist; otherwise fallback to floor)
  - The key is always findable on the same level as the locked door

### 2. Door States and Transitions

**2.1** State machine transitions:
`
Closed+Unlocked  --[push/click]--> Opening --> Open
Closed+Locked    --[correct key]--> Closed+Unlocked
Open             --[click/auto]---> Closing --> Closed+Unlocked
Any              --[damage >= durability]--> Destroyed
`

**2.2** A closed door (locked or unlocked) blocks:
  - Player movement (collision - solid tile)
  - Monster movement (collision - solid tile)
  - Line of sight (LOS checks return blocked)

**2.3** An open door does NOT block:
  - Movement through the doorway (the doorway tiles become walkable)
  - Line of sight through the doorway

**2.4** An open door's panel occupies space where it swung to. Tiles under the open door panel ARE blocked for movement (the physical panel is there).

### 3. Player Interaction

**3.1 Collision-Based Opening (Push):**
  - When the player moves into a closed, unlocked door, the door begins to swing
  - The swing angle is mapped to the player's push distance past the door position
  - If the player stops pushing, the door holds at its current angle
  - If the player reverses direction, the door does NOT auto-close (stays at current angle)
  - The door opens in the direction determined by the level's swing direction roll

**3.2 Click-Based Opening:**
  - Player clicks on a closed, unlocked door: door swings through its full arc smoothly
  - Player clicks on an open door: door swings back to closed smoothly
  - Animation plays at a configurable speed (degrees per second)

**3.3 Key-Based Unlocking:**
  - Player clicks on a locked door while holding the matching key in inventory
  - The key is consumed (removed from inventory)
  - The door transitions from Locked to Unlocked
  - The door does NOT automatically open after unlocking - player must push or click

**3.4 Locked Door Feedback:**
  - Clicking a locked door without the key: visual/text feedback (e.g., 'This door is locked')
  - Pushing against a locked door: door does not move, player stops (solid collision)

### 4. Monster Interaction

**4.1** Monsters in **Chase** or **Search** AI state (have seen the player recently):
  - When pathfinding encounters a closed, unlocked door: treat it as walkable
  - When the monster reaches the door tile: the door swings open fully (instant or fast animation)
  - Monsters can open doors but cannot close them

**4.2** Monsters in **Chase** or **Search** state encountering a locked door:
  - Cannot unlock doors (no key usage)
  - Switch to attacking the door using their normal `BaseDamage` at their normal attack interval
  - Door takes damage to durability. When durability reaches 0, door is destroyed.

**4.3** Monsters NOT in Chase/Search state (Idle, Wander, Return):
  - Treat closed doors as impassable walls for pathfinding
  - Do not interact with doors

**4.4** Monster door attack uses the same combat resolution as attacking any `IDamageable`:
  - Monster's `BaseDamage` vs door's `SurfaceHardness`
  - Damage applied to door's durability via `ApplyDamage`

### 5. Door Destruction

**5.1** Doors implement `IDamageable` with `Kind = WorldEntity`:
  - `SurfaceHardness` derived from door material's StructuralStrength
  - `CurrentHealth` = current durability (0.0 to 1.0 mapped to effective HP from material)
  - `MaxHealth` = max durability from material
  - `IsTargetable` = true when door exists (not destroyed)

**5.2** When durability reaches 0:
  - Door state becomes Destroyed
  - Door is removed from the DoorManager's active set
  - All tiles the door occupied become walkable floor
  - Door material is yielded (spawned as a DroppedItem or added to attacker's inventory if player)

**5.3** Both players and monsters can damage doors by attacking them.

### 6. Collision and Movement

**6.1** Closed doors: `SegmentWorld.IsWalkable` returns false for door tiles when the door is closed.

**6.2** Open doors: The doorway tiles become walkable. The tiles where the door panel rests after opening are blocked.

**6.3** During swing animation: tiles within the current swept arc of the door are blocked. As the door swings further, previously-swept tiles that are no longer under the door panel become unblocked.

**6.4** Implementation: `GameSessionController.ApplyZSliceToMapAtZ` sets density based on door state from `DoorManager`. Closed doors get positive density (solid). Open doors get negative density (walkable) at the doorway, positive density where the panel rests.

### 7. Line of Sight

**7.1** `MonsterAI.IsLosBlocked` (Bresenham ray): for each tile in the ray, query `DoorManager.IsDoorBlockingLos(x, y, z)`
  - Returns true if a closed door occupies that tile
  - Returns false if no door, or door is open, or door is destroyed

**7.2** This affects both monster-to-player LOS and player-to-monster LOS.

### 8. Pathfinding

**8.1** `AStarPathfinder.FindPath`: add door awareness via the existing `isExtraBlocked` callback or a new parameter.

**8.2** For monsters in Chase/Search state: closed unlocked doors are WALKABLE (monsters will path through them and open them on arrival).

**8.3** For monsters in other states: closed doors are BLOCKED (impassable).

**8.4** Locked doors: always blocked for pathfinding (monsters will attack them when adjacent, not path through).

### 9. Rendering

**9.1** Doors are rendered using `DoorTop.png` texture, rotated based on current swing angle.

**9.2** Rendering is done in `DungeonGameScene` using `SpriteBatch.Draw` with a rotation parameter centered on the hinge point.

**9.3** The rotation origin for the sprite is the hinge edge (not center).

**9.4** For multi-tile doors, the texture is scaled to cover the full door width.

**9.5** For double doors, each door leaf is rendered separately with its own rotation.

**9.6** Debug mode: doors rendered as colored rectangles. Brown = closed unlocked, Red = closed locked, Green = open, Gray = destroyed outline.

---

## Data Model

### DoorInstance
`
DoorInstance:
  DoorId: EntityId                    // Unique identifier
  DamageableId: EntityId              // Same as DoorId (IDamageable)
  AbsX, AbsY, AbsZ: long             // Absolute tile position (center of door)
  Width: int                          // Width in tiles (1-2 for single, half for double)
  FaceDirection: CardinalDirection    // Which way the door faces (N/S/E/W)
  HingeSide: DoorHingeSide            // Room or Corridor side
  SwingDirection: DoorSwingDirection  // Left or Right
  MaterialId: DefinitionId            // Door material (mat_wood, mat_iron, etc.)
  State: DoorState                    // Closed, Open, Opening, Closing, Destroyed
  IsLocked: bool                      // Whether the door is locked
  LinkedKeyId: EntityId?              // Key item ID that unlocks this door (null if not locked)
  CurrentAngleDegrees: float          // Current swing angle (0 = closed, up to 180)
  MaxSwingDegrees: float              // Maximum swing arc (default 180)
  Durability: double                  // Current durability (0.0 to MaxDurability)
  MaxDurability: double               // Max durability from material
  SurfaceHardness: double             // From material StructuralStrength
  IsDoubleLeaf: bool                  // True if this is one leaf of a double door
  PairedDoorId: EntityId?             // The other leaf of a double door (null for single)
  StructureId: int                    // Dungeon generation structure ID
`

### DoorState (enum)
`
Closed, Opening, Open, Closing, Destroyed
`

### DoorHingeSide (enum)
`
RoomSide, CorridorSide
`

### DoorSwingDirection (enum)
`
Left, Right
`

### DoorLevelConfig
`
DoorLevelConfig:
  LevelIndex: int
  DungeonIndex: int
  HingeSide: DoorHingeSide
  SwingDirection: DoorSwingDirection
`

### DoorMaterialConfig
`
DoorMaterialConfig:
  Entries: List<DoorMaterialEntry>

DoorMaterialEntry:
  MaterialId: DefinitionId
  MinDepth: int                       // Minimum dungeon depth (level index) for this material
  MaxDepth: int                       // Maximum dungeon depth
  Weight: int                         // Relative weight for random selection
`

### DoorManager
`
DoorManager:
  Doors: Dictionary<EntityId, DoorInstance>        // All doors by ID
  DoorsByPosition: Dictionary<(long,long,long), EntityId>  // Lookup by tile position
  LevelConfigs: Dictionary<(int,int), DoorLevelConfig>     // Per (dungeonIndex, levelIndex)

  Methods:
    GetDoorAt(x, y, z) -> DoorInstance?
    IsDoorBlockingMovement(x, y, z) -> bool
    IsDoorBlockingLos(x, y, z) -> bool
    OpenDoor(doorId, fullSwing: bool)
    CloseDoor(doorId)
    UnlockDoor(doorId, keyId) -> bool
    UpdateSwingAnimations(deltaSeconds)
    DestroyDoor(doorId) -> MaterialYield?
    GetBlockedTilesForDoor(doorId) -> HashSet<(long,long,long)>
`

---

## Rules and Constraints

1. Doors are only placed in dungeons (underground mode). Surface mode has no doors.
2. A single tile can belong to at most one door.
3. Double doors are always symmetric - left leaf swings left, right leaf swings right.
4. Per-level hinge side and swing direction apply to all single doors on that level.
5. Locked doors always have their key on the same dungeon level.
6. Keys are consumed on use (one key per locked door).
7. Monsters in Chase/Search can open unlocked doors; all other states treat doors as walls.
8. Monsters attack locked doors with normal combat damage.
9. Door destruction yields material and removes the door permanently.
10. Doors implement IDamageable with Kind = WorldEntity.
11. The DoorManager on CelestialBodyState is the authoritative store for all door state.
12. Door material is randomly selected from a depth-based configurable set during generation.
13. Push-to-open maps the player's physical displacement past the door to the swing angle.

---

## Cross-References

- **DungeonGeneration spec** (`docs/spec/Location/Area/Site/Dungeon/DungeonGeneration.md`): Door placement via DoorInfo/PlacedDoor
- **ItemStructure spec** (`docs/spec/WorldObject/Item/ItemStructure/ItemStructure.md`): Key items as ItemInstance
- **MaterialProperties spec** (`docs/spec/WorldObject/Material/MaterialProperties/MaterialProperties.md`): Material durability/hardness
- **Combat IDamageable** (`CoreGameEngine/Combat/IDamageable.cs`): Damage interface for doors
