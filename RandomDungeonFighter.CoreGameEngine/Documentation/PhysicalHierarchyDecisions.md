# Physical Hierarchy — Decisions & Architecture Handoff

> **Companion to:** `PhysicalHierarchyPlan.md`  
> **Purpose:** Capture every architectural decision, implementation pattern, and migration strategy so a new chat session can understand the *why* and *how* behind the Physical Hierarchy work without re-surveying the codebase.  
> **Last updated:** 2025-07-21  
> **Branch:** ImplementCrafting  

---

## Table of Contents

1. [Implementation Status at a Glance](#1-implementation-status-at-a-glance)
2. [Inheritance Hierarchy — As Built](#2-inheritance-hierarchy--as-built)
3. [Spatial System Architecture](#3-spatial-system-architecture)
4. [float/double Shadowing Pattern](#4-floatdouble-shadowing-pattern)
5. [Component Hierarchy](#5-component-hierarchy)
6. [Creature Architecture](#6-creature-architecture)
7. [ICreatureStats Decoupling Pattern](#7-icreaturestats-decoupling-pattern)
8. [CreatureStateController Composition](#8-creaturestatecontroller-composition)
9. [MonsterInstance Delegation Pattern](#9-monsterinstance-delegation-pattern)
10. [DTO Migration Strategy](#10-dto-migration-strategy)
11. [Species System](#11-species-system)
12. [Blood & Wound System (Stub)](#12-blood--wound-system-stub)
13. [Key Files Reference](#13-key-files-reference)
14. [Migration Status — What Remains](#14-migration-status--what-remains)
15. [Project Rules & Constraints](#15-project-rules--constraints)

---

## 1. Implementation Status at a Glance

| Phase | Description | Status |
|-------|-------------|--------|
| 1 | Foundation — IPhysical, IComposite, PhysicalBase, SpatialCoordinate.None | ✅ Complete (17 tests) |
| 2 | Component Hierarchy — ComponentObject, ItemPartComponent, BodyPartComponent, PartInstance migration | ✅ Complete |
| 3 | Species Definitions — SpeciesDefinition, BodyPartSlotTemplate, SpeciesBodyGenerator, 4 species | ✅ Complete (27 tests) |
| 4 | Spatial Unification — SpatialCoordinate on all entities, DTOs, SaveGameSerializer | ✅ Complete (core; GraphicsEngine pass & integration tests deferred) |
| 5 | Unified Entity Hierarchy | 🔄 **Partial** — 5.1–5.7 done, 5.8 deferred, 5.9 partial, 5.10 remaining |
| 6 | Blood & Wound System | ✅ Core Complete (services + tests; game loop wiring deferred) |
| 7 | Physical Mining & Resource Chunks | ⬜ Not started |
| 8 | Body-Part Rendering Integration | ⬜ Not started |
| 9 | Cleanup & Final Verification | ⬜ Not started |

### Phase 5 Detailed Status

| Sub-step | Description | Status |
|----------|-------------|--------|
| 5.1 | GameEntity extends PhysicalBase | ✅ Done |
| 5.2 | WorldObjectBase → WorldEntity rename | ✅ Done (with float shadowing) |
| 5.3 | CreatureEntity created | ✅ Done (fully implemented, ~260 lines) |
| 5.4 | CreatureStateController created | ✅ Done (fully implemented) |
| 5.5 | Character → CreatureEntity migration | ✅ Done — `Character : CreatureEntity` (thin subclass, adds only `HealthRegenPerSecond`) |
| 5.6 | MonsterInstance → CreatureEntity | ✅ Done — `MonsterInstance : Character` with `new` delegating accessors to `StateController` |
| 5.7 | Eliminate CharacterInstance bridge | ✅ Done — all runtime consumers use `ICreatureStats`; `CharacterInstance` kept for persistence only |
| 5.8 | DoorInstance extend WorldEntity | ⬜ **Deferred** — type conflicts (int Width vs float, double Durability vs float); high risk / low value |
| 5.9 | Update persistence | ✅ Partial — Monster/Door serialization unchanged (delegation pattern preserves API); CharacterDto not yet created |
| 5.10 | Integration tests | ⬜ Not done |

---

## 2. Inheritance Hierarchy — As Built

```
IPhysical (interface)
  └── PhysicalBase (abstract)
        │   double Width, Height, Depth
        │   DefinitionId MaterialId
        │   virtual double Volume => W×H×D
        │   virtual double Density => DensityResolver?(MaterialId) ?? 0
        │   virtual double Mass => Density × Volume
        │   Func<DefinitionId, double>? DensityResolver
        │
        ├── GameEntity (abstract)
        │     EntityId Id, string Name, string ObjectType
        │     virtual float Health/MaxHealth (100f default)
        │     float Durability/MaxDurability
        │     bool IsDestructible, IsActive
        │     │
        │     └── WorldEntity (abstract, was "WorldObjectBase")
        │           SpatialCoordinate Position
        │           float X, Y, Z (computed ← Position.Local)
        │           new float Width/Height/Depth (shadow PhysicalBase doubles)
        │           float Rotation, Scale, CollisionRadius
        │           bool IsVisible
        │           │
        │           ├── CreatureEntity : IComposite<BodyPartComponent>, IDamageable, ICreatureStats
        │           │     SpeciesId, BodyParts, BloodState Blood
        │           │     Stats, Resources (Lifeforce/Stamina/Essence)
        │           │     Inventory, Equipment, MaterialBag
        │           │     Vision (Range/Arc/Facing)
        │           │     CreatureStateController? StateController
        │           │     override Mass => sum of body part masses
        │           │     │
        │           │     └── Character : CreatureEntity
        │           │           HealthRegenPerSecond (only addition)
        │           │           CharacterRace/Class/Kind enums defined here
        │           │           │
        │           │           └── MonsterInstance : Character (sealed)
        │           │                 MonsterConfig? Config
        │           │                 MonsterState enum
        │           │                 `new` properties delegating to StateController
        │           │                 override ApplyDamage(), IsTargetable
        │           │
        │           ├── Tile : WorldEntity
        │           │     int GridX/GridY/LayerDepth (computed ← Position.Segment)
        │           │     TileType, IsWalkable, IsMined, etc.
        │           │
        │           ├── CorpseEntity : WorldEntity
        │           │     DepthLevel (computed ← Z)
        │           │
        │           ├── DroppedItemEntity : WorldEntity (in WorldObjects/)
        │           │     DepthLevel (computed ← Z)
        │           │
        │           └── PlaceholderEntity : WorldEntity
        │                 Used by content providers (Dungeon/Space/Rock)
        │
        └── ComponentObject (abstract)
              EntityId ComponentId, DefinitionId DefinitionId
              DurabilityState Durability, InstabilityState Instability
              Transform3D Transform
              │
              ├── ItemPartComponent  (crafting parts)
              ├── BodyPartComponent  (creature body parts)
              └── PlantPartComponent (stub)
```

**DoorInstance** is currently a standalone sealed class implementing `IDamageable` — it does NOT extend `WorldEntity`. This was a deliberate deferral (5.8) due to type conflicts:
- `DoorInstance.Width` is `int` (tiles), `WorldEntity.Width` is `float` (render units)
- `DoorInstance.Durability` is `double`, `GameEntity.Durability` is `float`
- 40+ consumer sites would need updating for low architectural value at this stage

---

## 3. Spatial System Architecture

### Core Types

| Type | Kind | Fields | Purpose |
|------|------|--------|---------|
| `SpatialCoordinate` | readonly record struct | `SegmentAddress Segment`, `LocalPosition Local` | Universal position type |
| `SegmentAddress` | readonly record struct | `long SegX, SegY, SegZ` | Segment in the universal sparse 3D grid |
| `LocalPosition` | readonly record struct | `float X, Y, Z` | Offset within a segment |

### Sentinel Values

| Sentinel | Meaning | Usage |
|----------|---------|-------|
| `SpatialCoordinate.None` | Not placed in world | Inventory items, held objects |
| `SegmentAddress.Invalid` | `(long.MinValue, long.MinValue, long.MinValue)` | Used by `SpatialCoordinate.None` |
| `SegmentAddress.Origin` | `(0, 0, 0)` | Default segment |
| `LocalPosition.Zero` | `(0f, 0f, 0f)` | Zero offset |

### Encoding Per Entity Type

Different entity types encode their coordinates differently within the same `SpatialCoordinate` structure. This is a pragmatic choice driven by what each entity's legacy coordinate system looked like:

| Entity Type | Segment Usage | Local Usage | Rationale |
|-------------|--------------|-------------|-----------|
| **Tile** | `SegX=GridX, SegY=GridY, SegZ=LayerDepth` | `Zero` | Tiles are integer-addressed; segment address encodes grid position directly |
| **DoorInstance** | `SegX=AbsX, SegY=AbsY, SegZ=AbsZ` | `Zero` | Doors use absolute tile coordinates (long), same as tiles |
| **MonsterInstance** | `Origin` (or segment if cross-segment) | `X=float, Y=float, Z=DepthLevel` | Monsters have sub-tile float positions; depth as integer in Z |
| **CorpseEntity** | Inherited from WorldEntity | `X, Y, Z=DepthLevel` | Same as monsters |
| **DroppedItemEntity** | Inherited from WorldEntity | `X, Y, Z=DepthLevel` | Same as monsters |
| **Inventory items** | `Invalid` (via `None`) | `Zero` | Not in world |

**Key insight:** The `SegmentAddress` vs `LocalPosition` split allows the same type to represent both integer grid coordinates (via segment) and sub-tile float coordinates (via local). This avoids needing separate coordinate types for tiles vs creatures.

### Computed Accessors

Each entity exposes legacy-compatible computed properties backed by `Position`:

```csharp
// WorldEntity — float sub-tile coordinates via Local
public float X { get => Position.Local.X; set => Position = new(..., new LocalPosition(value, ...)); }

// Tile — integer grid coordinates via Segment
public int GridX => (int)Position.Segment.SegX;

// DoorInstance — long absolute coordinates via Segment
public long AbsX => Position.Segment.SegX;

// MonsterInstance — integer depth from float Z
public int DepthLevel { get => (int)Z; set => Z = value; }
```

---

## 4. float/double Shadowing Pattern

### The Problem

`PhysicalBase` uses `double` for Width/Height/Depth (physics precision). All existing rendering code and ~100+ call sites use `float`. Changing the entire rendering pipeline to `double` would be massive churn with no value.

### The Solution

`WorldEntity` uses `new float` properties that shadow `PhysicalBase`'s `double` properties with explicit casts:

```csharp
// WorldEntity.cs
public new float Width
{
    get => (float)base.Width;   // double → float for rendering
    set => base.Width = value;  // float → double for physics
}
```

### Why This Works

- **Rendering code** sees `float Width/Height/Depth` — zero changes needed.
- **Physics code** can access `double` precision via `PhysicalBase` reference or explicit cast.
- **Components** (`ComponentObject : PhysicalBase`) keep `double` natively — no shadowing needed since components are not rendered directly.
- The `new` keyword is intentional, not accidental — it's documented in the class.

### Implications

- When accessing Width/Height/Depth through a `WorldEntity` reference (or any subclass), you get `float`.
- When accessing through a `PhysicalBase` or `GameEntity` reference, you get `double`.
- This is acceptable because rendering always uses concrete types, and physics calculations that need `double` access via `IPhysical` or `PhysicalBase`.

---

## 5. Component Hierarchy

### Design Rationale

Components represent discrete physical pieces that make up a composite object. All components share `PhysicalBase` for mass calculation and add identity, durability, instability, and a 3D transform.

### ComponentObject (Abstract Base)

```
ComponentObject : PhysicalBase
  ├── EntityId ComponentId      — unique runtime identity
  ├── DefinitionId DefinitionId — link to definition data
  ├── DurabilityState Durability — structural integrity (0=destroyed, 1=pristine)
  ├── InstabilityState Instability — magical/structural instability
  └── Transform3D Transform     — position/rotation/scale relative to parent composite
```

### Specialised Subtypes

| Subtype | Purpose | Key Properties |
|---------|---------|---------------|
| `ItemPartComponent` | Crafting system parts | `MQ` (Material Quality), `AQ` (Assembly Quality), `PartId` alias, `Transform2D` bridging accessor |
| `BodyPartComponent` | Creature body parts | `PartType`, `JointType`, `Tissues`, `WoundSeverity`, `BleedRateMultiplier`, `ActiveBleedRate` |
| `PlantPartComponent` | Future plant system (stub) | `GrowthStage`, `MoistureLevel` |

### Transform2D ↔ Transform3D Bridge

`ItemPartComponent` provides a `Transform2D` accessor that projects the 3D transform down for 2D rendering compatibility:

```csharp
public Transform2D Transform2D
{
    get => Transform.To2D();
    set => Transform = Transform3D.From2D(value);
}
```

This preserves backward compat for all existing crafting UI code that uses `Transform2D`.

### ResourceChunkObject

`ResourceChunkObject : PhysicalBase` — not a component (no parent composite), but a standalone physical chunk with `Purity` and `Yield`. Used for mined resource chunks. Mass derived from `PhysicalBase` (Density × Volume).

---

## 6. Creature Architecture

### CreatureEntity — The Unified Creature Type

`CreatureEntity` is the single type for all living creatures (players and monsters). It extends `WorldEntity` (spatial presence) and implements three interfaces:

| Interface | Purpose |
|-----------|---------|
| `IComposite<BodyPartComponent>` | Body is a composite of physical parts; mass = sum of parts |
| `IDamageable` | Standard combat interaction (damage, health, targetability) |
| `ICreatureStats` | Decoupled contract for Items/crafting systems |

### Key Properties & Systems

| Category | Properties |
|----------|-----------|
| **Species** | `string SpeciesId` |
| **Body** | `List<BodyPartComponent> BodyParts`, `SetBodyParts()`, `Mass` override (sum of parts) |
| **Blood** | `BloodState Blood`, `RecalculateBlood()` (from mass × 0.07 L/kg) |
| **Stats** | `Strength`, `Dexterity`, `Intelligence`, `CraftingSkill`, `Dictionary<string, double> Stats` |
| **Resources** | `LifeforceCurrent/Max/RegenPerSecond`, `StaminaCurrent/Max/RegenPerSecond`, `Essence` |
| **Vision** | `VisionRange`, `VisionArcDegrees`, `FacingAngle` |
| **Storage** | `Inventory`, `Equipment`, `MaterialBag` (List<MaterialStack>, temporary until Phase 7) |
| **Body Material** | `BodyMaterialId`, `SurfaceHardness`, `ResolveSurfaceHardness(defs)` |
| **Classification** | `CharacterRace Race`, `CharacterClass Class`, `CharacterKind Kind`, `float BaseDamage` |
| **State** | `CreatureStateController? StateController` (nullable composition) |
| **Combat** | `IsDead`, `IsTargetable` (virtual), `ApplyDamage()` (virtual — direct HP for now, blood-based in Phase 6) |

### Character (Thin Subclass)

`Character : CreatureEntity` adds only `float HealthRegenPerSecond`. Also defines the `CharacterRace`, `CharacterClass`, `CharacterKind` enums. This is a minimal subclass — nearly all character logic lives in `CreatureEntity`.

### Health System — Current vs Future

**Current (Phase 5):** Health/MaxHealth are direct `float` properties inherited from `GameEntity` (made `virtual`). `ApplyDamage()` reduces Health directly. Death when Health ≤ 0.

**Future (Phase 6):** Health will be derived from `BloodState.BloodRatio`. Death occurs when blood volume reaches zero. `ApplyDamage()` will route through wound/bleed system. The `BloodState` type already exists with `FromMass()` factory, `BloodRatio`, and `IsLethalLoss` — it's wired into `CreatureEntity.Blood` but not yet used for combat.

---

## 7. ICreatureStats Decoupling Pattern

### The Problem

The Items/crafting system originally depended on `CharacterInstance` — a flat data class with stats, resources, and inventory references. This created tight coupling between Items and the character model.

### The Solution

`ICreatureStats` is an interface exposing only what the Items system needs:

```
ICreatureStats
  ├── EntityId CharacterId
  ├── double CurrentCarryMass / MaxCarryMass
  ├── double LifeforceCurrent / LifeforceMax / LifeforceRegenPerSecond
  ├── double StaminaCurrent / StaminaMax / StaminaRegenPerSecond
  ├── double Essence
  ├── double Strength / Dexterity / Intelligence / CraftingSkill
  └── Dictionary<string, double> Stats
```

**Implemented by:**
- `CreatureEntity` (primary — production use)
- `CharacterInstance` (temporary bridge — still has ~71 reference sites to migrate in Phase 5.7)

### Migration Path

Phase 5.7 is **complete**. All Items system services now accept `ICreatureStats` instead of `CharacterInstance` for runtime/computation parameters. `CharacterInstance` is retained only for persistence deserialization (`FromDto`/`LoadCharacter`) and ad-hoc construction (`StructuralStressService`). Bridge methods `ToItemsCharacter()` and `UpdateFromItemsCharacter()` have been removed from `CreatureEntity`.

---

## 8. CreatureStateController Composition

### Design Rationale

State management is **composed** onto `CreatureEntity` rather than inherited. This means:
- Simple creatures (props, NPCs with no AI) can have `StateController = null`.
- The same controller type serves both monsters (AI-driven) and players (mode-driven).
- New creature types don't need to inherit state management complexity.

### Controller Kind

`CreatureStateKind` enum discriminates between `Player` and `Monster` controllers.

### Monster AI State

| Property | Type | Purpose |
|----------|------|---------|
| `Behavior` | `AiBehavior` | Current AI mode (Idle/Wander/Chase/Attack/CombatRecovery/Search/Return/Dead) |
| `Tier` | `SimulationTier` | Distance-based simulation detail |
| `EverActivated` | `bool` | Once in Full tier, stays Full until death |
| `AttackCooldownRemaining` | `float` | Seconds until next attack allowed |
| `SwingTimer/SwingDuration` | `float` | Visual weapon swing animation timing |
| `TimeSinceDeath` | `float` | Corpse fade/cleanup timer |
| `FootstepAccum` | `float` | Sound triggering distance |
| `StateTimer` | `float` | Current AI state duration timer |
| `WasRecentlyHit` | `bool` | CombatRecovery → re-engage flag |
| `CurrentPath` | `(int X, int Y)[]?` | A* pathfinding result |
| `PathIndex` | `int` | Current waypoint in path |
| `LastKnownTargetPos` | `(float,float)?` | Investigation target after losing sight |
| `OriginRoomCenterX/Y` | `float` | Spawn room center for room-bound wandering |
| `OriginRoomRadius` | `int` | Spawn room extent |
| `IsCorridorSpawn` | `bool` | Corridor vs room spawn |
| `CarriedKeyId` | `EntityId?` | Key item transferred to corpse on death |

### Player State

`PlayerState` enum: `Normal`, `Mapping`, `Crafting`. Stored in `PlayerMode` property.

---

## 9. MonsterInstance Delegation Pattern

### The Problem

`MonsterInstance` had ~44+ consumer sites accessing AI state properties directly (e.g., `monster.Behavior`, `monster.SwingTimer`). Moving all AI state to `CreatureStateController` would require updating every consumer.

### The Solution

`MonsterInstance` uses `new` keyword properties that delegate to `StateController`:

```csharp
public new AiBehavior Behavior
{
    get => StateController!.Behavior;
    set => StateController!.Behavior = value;
}
```

**Benefits:**
- Zero changes needed in MonsterSpawner, MonsterAI, MonsterService, MonsterBudget, MonsterWeaponGenerator, or any other consumer.
- `StateController` is auto-created in `MonsterInstance` constructor with `ControllerKind = Monster`.
- Same data, same API, new architecture underneath.

**The `!` operator** is safe here because the constructor guarantees `StateController` is never null for a `MonsterInstance`.

### MonsterInstance also has its own overrides

- `ApplyDamage()` — overrides `CreatureEntity`'s version to set `WasRecentlyHit` and transition to `MonsterState.Dead`.
- `IsTargetable` — checks `State == Alive && Health > 0` instead of the base `!IsDead && IsActive`.

---

## 10. DTO Migration Strategy

### Forward & Backward Compatible Serialization

All entity DTOs use a dual-field pattern for `SpatialCoordinate`:

```csharp
// In MonsterInstanceDto (example)
public SpatialCoordinateDto? Position { get; set; }  // New format
public float X { get; set; }                          // Legacy flat field
public float Y { get; set; }                          // Legacy flat field
public int DepthLevel { get; set; }                   // Legacy flat field
```

### SpatialCoordinateDto

```csharp
public sealed record SpatialCoordinateDto(
    long SegX, long SegY, long SegZ,
    float LocalX, float LocalY, float LocalZ);
```

### Serialize (Write)

Both formats are written:
```csharp
dto.Position = ToSpatialCoordinateDto(monster.Position);
dto.X = monster.X;  // Also write legacy for backward compat
```

### Deserialize (Read)

Legacy fallback:
```csharp
if (dto.Position is { } pos)
    monster.Position = FromSpatialCoordinateDto(pos);
else
    // Reconstruct from legacy flat fields
    monster.Position = new SpatialCoordinate(SegmentAddress.Origin, new LocalPosition(dto.X, dto.Y, dto.DepthLevel));
```

### DTOs Updated

| DTO | Position? Added | Legacy Fields Kept |
|-----|----------------|-------------------|
| `MonsterInstanceDto` | ✅ | X, Y, DepthLevel |
| `CorpseEntityDto` | ✅ | X, Y, DepthLevel |
| `DroppedItemEntityDto` | ✅ | X, Y, DepthLevel |
| `DoorInstanceDto` | ✅ | AbsX, AbsY, AbsZ |
| `PlayerPositionDto` | Already 6-field | N/A |

---

## 11. Species System

### Architecture

| Type | File | Purpose |
|------|------|---------|
| `SpeciesDefinition` | `Physical/Species/SpeciesDefinition.cs` | Body blueprint — part slots, scale constraints, default material |
| `BodyPartSlotTemplate` | `Physical/Species/BodyPartSlotTemplate.cs` | Per-slot config — count range, dimension ranges, bleed multiplier, tissues |
| `SpeciesCombatProfile` | `Physical/Species/SpeciesCombatProfile.cs` | Combat tuning — base damage, cooldown, range, vision, loot |
| `SpeciesSpawnProfile` | `Physical/Species/SpeciesSpawnProfile.cs` | Spawn rules — depth range, per-level cap, chance, stat scaling |
| `SpeciesBodyGenerator` | `Physical/Species/SpeciesBodyGenerator.cs` | Service — generates `List<BodyPartComponent>` from definition + seed |
| `SpeciesDefinitionStore` | `Physical/Species/SpeciesDefinitionStore.cs` | Registry — holds all species data, keyed by `string SpeciesId` |
| `InitialSpeciesData` | `Physical/Species/InitialSpeciesData.cs` | Bootstrap — Human, Elf, Dwarf, Orc definitions |

### Initial Species

| Species | Height Range | Key Characteristics |
|---------|-------------|-------------------|
| Human | 1.6–1.9m | Baseline proportions |
| Elf | 1.7–2.1m | Taller, narrower dimensions |
| Dwarf | 0.9–1.3m | Shorter, broader/stockier |
| Orc | 1.7–2.2m | Taller, broader, combat profile from MonsterConfig("orc") |

### Body Generation

`SpeciesBodyGenerator.Generate(species, seed)`:
1. For each `BodyPartSlotTemplate`: roll count in [Min, Max], roll dimensions in ranges.
2. Scale proportionally so total body height falls within species constraints.
3. Assign `MaterialId` from template override or species default (`mat_flesh`).
4. Each part's mass auto-computed via `PhysicalBase` (Density × Volume).
5. **Deterministic**: same seed → same body (verified by tests).

### Current Integration Status

Species definitions and body generator exist and are tested (27 tests), but are **not yet wired into MonsterSpawner** — monsters are still created with `MonsterConfig`. Phase 5.6 notes this as deferred: "Body parts populated from SpeciesBodyGenerator — deferred (cosmetic, no functional impact yet)."

---

## 12. Blood & Wound System — ✅ Core Complete

### BloodState — Active

`BloodState` (`Physical/Body/BloodState.cs`) is a sealed class with:
- `double TotalVolume` — proportional to creature mass (0.07 L/kg)
- `double CurrentVolume` — decreases from wounds
- `BloodType Type` — `Normal` or `Acidic`
- `uint BloodColorPacked` — RGBA for splatter rendering
- `double BloodRatio` — current/total (0.0 = dead, 1.0 = full)
- `bool IsLethalLoss` — true when current ≤ 0
- `static BloodState FromMass(double kg, BloodType)` — factory

### Current Wiring

- `CreatureEntity.Blood` — initialized as `new BloodState()` (empty/default), recalculated from mass when body parts are set.
- `CreatureEntity.Health` — **now derived from blood ratio × MaxHealth** when body parts exist; falls back to direct float when no body parts.
- `CreatureEntity.ApplyDamage()` — routes through wound system: selects body part via `HitLocationService`, applies wound via `WoundService`. Falls back to direct HP when no body parts.
- `MonsterInstance.ApplyDamage()` — delegates to `base.ApplyDamage()`, then adds `WasRecentlyHit` flag and `MonsterState.Dead` transition.
- `BloodSpeedMultiplier` / `BloodStrengthMultiplier` — linear with blood ratio (not yet wired into movement/combat).

### Services Created

| Service | File | Purpose |
|---------|------|---------|
| `WoundService` | `Physical/Body/WoundService.cs` | Applies wounds to body parts; severity from damage/mass ratio; escalation on re-hit |
| `BleedService` | `Physical/Body/BleedService.cs` | Per-tick blood drain from summed bleed rates; death detection |
| `HitLocationService` | `Physical/Body/HitLocationService.cs` | Volume-weighted body part selection by HitZone (Upper/Middle/Lower/Random) |

### What Remains for Phase 6

- Wire `BleedService.Update()` into game loop (`GameSessionController` + `MonsterService`)
- Wire `BloodSpeedMultiplier`/`BloodStrengthMultiplier` into movement speed and combat damage
- Visual integration: blood splatter count from wound severity
- Persistence: serialize/deserialize wound state and blood volume

---

## 13. Key Files Reference

### Core Hierarchy

| File | Purpose |
|------|---------|
| `Physical/IPhysical.cs` | Mass/Volume/Density contract |
| `Physical/IComposite.cs` | Composite mass aggregation contract |
| `Physical/PhysicalBase.cs` | Abstract base — dimensions, material, mass = density × volume |
| `Models/GameEntity.cs` | Identity + simple HP — extends PhysicalBase |
| `WorldObjects/WorldEntity.cs` | Spatial presence — extends GameEntity, float shadowing |
| `Physical/CreatureEntity.cs` | Unified creature — body parts, blood, stats, resources, combat |
| `Physical/CreatureStateController.cs` | AI/player state composition |
| `Physical/ICreatureStats.cs` | Decoupled interface for Items system |

### Entities

| File | Purpose |
|------|---------|
| `Models/Character.cs` | Thin subclass of CreatureEntity (+ HealthRegenPerSecond) |
| `Monsters/MonsterInstance.cs` | Monster — extends Character, delegates AI to StateController |
| `Doors/DoorInstance.cs` | Door — standalone sealed class, IDamageable (NOT WorldEntity) |
| `WorldObjects/Tile.cs` | Tile — extends WorldEntity, grid coords via Segment |
| `Monsters/WorldEntity.cs` | CorpseEntity + Monsters.DroppedItemEntity (separate from WorldObjects.WorldEntity) |
| `WorldObjects/DroppedItemEntity.cs` | WorldObjects version of dropped item |
| `WorldObjects/PlaceholderEntity.cs` | Used by content providers |

### Components

| File | Purpose |
|------|---------|
| `Physical/Components/ComponentObject.cs` | Abstract component base |
| `Physical/Components/ItemPartComponent.cs` | Crafting parts |
| `Physical/Components/BodyPartComponent.cs` | Creature body parts |
| `Physical/Components/PlantPartComponent.cs` | Stub for future plant system |
| `Physical/ResourceChunkObject.cs` | Mined resource chunk |

### Spatial

| File | Purpose |
|------|---------|
| `Spatial/SpatialCoordinate.cs` | Universal position (Segment + Local) |
| `Spatial/SegmentAddress.cs` | Grid segment address (long × 3) |
| `Spatial/LocalPosition.cs` | Within-segment offset (float × 3) |

### Species

| File | Purpose |
|------|---------|
| `Physical/Species/SpeciesDefinition.cs` | Body blueprint |
| `Physical/Species/BodyPartSlotTemplate.cs` | Per-part-slot config |
| `Physical/Species/SpeciesCombatProfile.cs` | Combat tuning extracted from MonsterConfig |
| `Physical/Species/SpeciesSpawnProfile.cs` | Spawn rules extracted from MonsterConfig |
| `Physical/Species/SpeciesBodyGenerator.cs` | Generates body parts from definition |
| `Physical/Species/SpeciesDefinitionStore.cs` | Registry for species data |
| `Physical/Species/InitialSpeciesData.cs` | Human/Elf/Dwarf/Orc bootstrap |

### Persistence

| File | Purpose |
|------|---------|
| `Models/SaveGameDocument.cs` | All DTOs including SpatialCoordinateDto |
| `Gameplay/SaveGameSerializer.cs` | To/FromSpatialCoordinateDto helpers, legacy fallback |

### Support Types

| File | Purpose |
|------|---------|
| `Items/Common/Primitives.cs` | Transform2D, Transform3D, DurabilityState, InstabilityState records |
| `Physical/Body/BloodState.cs` | Blood volume tracking (stub for Phase 6) |
| `Items/Instances/CharacterInstance.cs` | Persistence-only bridge — implements `ICreatureStats`, ~8 refs remaining (deserialization only) |
| `Items/Instances/PartInstance.cs` | Legacy stub — retained for a few remaining sites |

---

## 14. Migration Status — What Remains

### Phase 5.7: CharacterInstance Elimination — ✅ Complete

All ~71 reference sites migrated from `CharacterInstance` to `ICreatureStats`. Bridge methods removed. `CharacterInstance` retained as lightweight persistence-only class (~8 remaining references in deserialization paths).

Services updated: `IItemSystemFacade`, `ItemSystemFacade`, `IDerivedStatsService`, `DerivedStatsService`, `IAssemblyAnalysisService`, `AssemblyAnalysisService`, `CombatResolutionService`, `CombatDamageService`, `CombatSwingOrchestrator`, `EffectsContextBuilder`, `IEffectsEngine`, `IMagicFlowSolver`, `IStressSolver`, `IValidationService`, `ValidationService`, `IMagicalReinforcementService`, `MagicalReinforcementService`, `IMagicCollapseService`, `MagicCollapseService`, `ILifeforceService`, `LifeforceService`, `IStaminaService`, `StaminaService`, `IMultiplayerIntegrityService`, `IPersistenceService`, `IItemSerializer`, `ItemSerializer`, `MiningSwingHandler`, `CombatModels`, `CombatSwingModels`.

### Phase 5.8: DoorInstance → WorldEntity (Deferred)

**Decision: DEFERRED** due to type conflicts:
- `DoorInstance.Width` = `int` (tiles) vs `WorldEntity.Width` = `float` (render units)
- `DoorInstance.Durability` = `double` vs `GameEntity.Durability` = `float`
- ~40 consumer sites would need updating
- Low architectural value — door already has `SpatialCoordinate Position` and `IDamageable`

If pursued later, would need:
- Rename `DoorInstance.Width` to `DoorWidthTiles` or similar
- Use `WorldEntity.Width` for rendering width
- Reconcile Durability types

### Phase 4.9: GraphicsEngine Rendering Updates (Deferred)

Several rendering classes in GraphicsEngine still need updating to read from new unified types:
- `DungeonGameScene`, `MonsterRenderer`, `DungeonTileRenderer`, `DoorInteractionHandler`, `ItemPickupHandler`, `DebugOverlayRenderer`, `MiningSwingHandler`

These work currently because the delegation pattern preserves the same property API, but they should be updated for conceptual cleanliness.

### Phase 6–9: Not Started

See `PhysicalHierarchyPlan.md` for full details on remaining phases.

---

## 15. Project Rules & Constraints

These rules from `.github/copilot-instructions.md` apply to all work:

1. **Do not modify Nez project** (`Nez-master/`). All fixes in user projects only.
2. **Do not modify old Desktop project** (`RandomDungeonFighter.Desktop/`). Focus on `RandomDungeonFighter.GraphicsEngine`.
3. **Separation of concerns**: only graphics rendering in Desktop/GraphicsEngine. Core logic in CoreGameEngine.
4. **Universe architecture**: flat grid model with `SpatialCoordinate`. Galaxies/solar systems/celestial bodies are named regions (metadata), not nested spatial volumes.
5. **CelestialBody** is the confirmed generic term for any physical object in the universe hierarchy.
6. **Spec source of truth**: `RandomDungeonFighter.Specification/docs/spec/` for game design.

### Build Status

- **Last verified build:** Green (after Phase 6 core completion)
- **Test status:** 229/246 passing (13 pre-existing dungeon generation failures, unrelated to this work)
- **Phase 6 tests:** 26 new tests, all passing (WoundService, BleedService, HitLocationService, CreatureBloodHealth)

---

*This document should be read alongside `PhysicalHierarchyPlan.md` which contains the detailed task checklists and dependency graph.*
