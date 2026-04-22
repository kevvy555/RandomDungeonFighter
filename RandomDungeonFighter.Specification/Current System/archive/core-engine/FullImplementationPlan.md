# Full Implementation Plan — Combat, Durability & Universal Targets

> **Status**: Analysis complete — no implementation yet  
> **Supersedes**: `MiningItemIntegration_Plan.md` (which covered Phases 1–5 for mining only)  
> **Scope**: Incorporates all discussed ideas: mining integration, durability/degradation, universal attack targets, and the full combat resolution pipeline

---

## Table of Contents

1. [Architecture Overview](#1-architecture-overview)
2. [Two Degradation Paths — Stress vs Durability](#2-two-degradation-paths)
3. [Universal Target Architecture (IDamageable)](#3-universal-target-architecture)
4. [Current State Audit](#4-current-state-audit)
5. [Phase 1 — Foundation Services](#5-phase-1--foundation-services)
6. [Phase 2 — Durability System](#6-phase-2--durability-system)
7. [Phase 3 — Universal Target Abstraction](#7-phase-3--universal-target-abstraction)
8. [Phase 4 — Combat Resolution Pipeline](#8-phase-4--combat-resolution-pipeline)
9. [Phase 5 — Mining Orchestrator](#9-phase-5--mining-orchestrator)
10. [Phase 6 — GraphicsEngine Integration & HUD](#10-phase-6--graphicsengine-integration--hud)
11. [Phase 7 — Polish & Tuning](#11-phase-7--polish--tuning)
12. [Dependency Graph](#12-dependency-graph)
13. [File Inventory](#13-file-inventory)
14. [Design Decisions (Resolved)](#14-design-decisions-resolved)
15. [Implications of Decisions on Plan](#15-implications-of-decisions-on-plan)

---

## 1. Architecture Overview

The combat/interaction system has two independent axes and one universal entry point:

```
Player performs action (mine, attack, use) on [any target]
    │
    ├─→ WEAPON SIDE (Item System — per-part physics)
    │     ├─ DerivedStatsService    → damage potential, handling, speed
    │     ├─ StructuralStressService → weapon joint stress (catastrophic)
    │     ├─ DurabilityService [NEW] → weapon part wear (gradual)
    │     ├─ EffectsEngine          → weapon enchantments / status
    │     ├─ InstabilityEngine [NEW] → magic instability accumulation
    │     └─ DetachCascadeService [NEW] → cascade if joints fail
    │
    └─→ TARGET SIDE (Universal — IDamageable contract) [NEW]
          ├─ IDamageable.ReceiveDamage(DamageContext)
          ├─ Target-specific resistance / absorption
          └─ Target-specific destruction / reaction
```

### Key Principles

- **Weapon-side** resolution is always the same regardless of what you're hitting (ore, monster, furniture, another player)
- **Target-side** resolution varies by target type but enters through a single interface
- **Stress** (per-connection) and **Durability** (per-part) are separate degradation paths that can feed into each other
- Everything is **deterministic** given the same inputs (spec requirement)
- The `CombatResolutionService` orchestrates both sides into a single pipeline

---

## 2. Two Degradation Paths

### Path A: Structural Stress → Detachment (Catastrophic / Immediate)

| Property | Value |
|----------|-------|
| **Scope** | Per-connection (joint between two parts) |
| **State** | `ItemStressState.ConnectionStress[key]` — accumulated stress |
| **Trigger** | Single impact where accumulated stress > joint tolerance |
| **Result** | Part(s) physically separate from the item |
| **Recovery** | Repair/reforge (stress can be reset) |
| **Material driver** | `StructuralStrength` → joint tolerance |
| **Existing service** | `StructuralStressService.ApplyImpact()` ✅ |
| **Example** | Sword blade snaps off handle from hitting adamantine ore |

### Path B: Durability → Degradation (Gradual / Wear)

| Property | Value |
|----------|-------|
| **Scope** | Per-part (each `PartInstance` individually) |
| **State** | `DurabilityState(double Current01)` — 0.0 destroyed to 1.0 pristine |
| **Trigger** | Every use: contact part takes primary wear, connected parts take reduced wear |
| **Result** | Part effectiveness decreases → eventually "spent" |
| **Recovery** | Repair restores durability; cannot exceed original max without reforge |
| **Material driver** | `Durability` material property → wear resistance |
| **Existing service** | Field exists, **no service decrements it** ⬜ |
| **Example** | Blade gradually dulls over 200 swings; handle frays over 500 |

### How They Interact

```
                    Durability drops
                         │
                         ▼
           Part effectiveness decreases
           (damage, structural contribution)
                         │
                         ▼
        Weakened part contributes less to joint tolerance
                         │
                         ▼
          Joint that was previously safe may now fail
                         │
                         ▼
              Stress > reduced tolerance → DETACH
```

A part at 50% durability contributes less structural strength to its connections. This naturally creates a degradation → failure cascade without any special coupling logic — the tolerance computation in `StructuralStressService.ComputeJointTolerance()` uses effective material properties, which would be scaled by durability.

### Durability Thresholds & Condition Tiers

| Durability Range | Condition | Gameplay Effect | Visual |
|-----------------|-----------|-----------------|--------|
| 1.0 – 0.8 | Pristine | Full effectiveness | Clean, full color |
| 0.8 – 0.5 | Worn | Minor stat reduction (–5% to –15% effectiveness) | Light scratches, slight desaturation |
| 0.5 – 0.2 | Damaged | Significant reduction (–15% to –40%), increased stress vulnerability | Visible cracks, color shift |
| 0.2 – 0.05 | Critical | Severe reduction (–40% to –80%), high stress vulnerability | Heavy damage, flashing/red tint |
| < 0.05 | Broken/Spent | Part non-functional, may trigger detachment | Grey-out, unusable |

### Overall Item Condition

Aggregate from per-part durability, weighted by structural importance:
```
itemCondition = Σ(part.Durability.Current01 × structuralWeight) / Σ(structuralWeight)
```
Where `structuralWeight`:
- Structural parts: 1.0
- Finishing parts (contact surfaces): 0.7
- Augment parts: 0.3

This aggregate lives in `DerivedStatsService` since it already computes item-level stats from per-part data.

---

## 3. Universal Target Architecture

### The Problem

Currently two completely separate damage systems with no shared abstraction:

1. **Tile/World attack** (`GameSessionController.TryAttackAt`): Flat `float damage` → subtract from `tile.Durability` → hardcoded string type checks (`"Wall"`, `"Floor"`)
2. **Character combat** (`ICombatResolutionService`): Full item-physics pipeline but locked to `CharacterInstance Defender`

Every new attackable type (furniture, monster, environmental object) would need another hardcoded branch.

### The Solution: `IDamageable` Interface

A universal contract that any attackable thing implements:

```
IDamageable
├── DamageableType       → what category (Tile, Entity, Item, Character)
├── Hardness             → how much it resists damage (maps to TargetHardnessMultiplier)
├── IsDestructible       → can it be damaged at all
├── CurrentDurability    → remaining HP/durability
├── MaxDurability        → maximum HP/durability
├── ReceiveDamage(ctx)   → apply damage, return result
└── OnDestroyed()        → type-specific destruction behavior
```

### Who Implements IDamageable

| Type | Exists Today | Durability Model | Destruction Behavior | Hardness Source |
|------|-------------|-----------------|---------------------|-----------------|
| **Tile** (walls, floors) | `Tile : WorldObjectBase : GameEntity` | `GameEntity.Durability` (simple float) | Convert tile type, expose layer, rebuild map | Material: `MaterialDef.BaseProps.StructuralStrength` via `Tile.MaterialId` |
| **Character/Monster** | `Character : GameEntity` (Monster extends Character) | `GameEntity.Health` | Death, loot drop, XP award | Equipped armor aggregate |
| **Dropped Item** | New: `DroppedItemEntity : WorldObjectBase` | Full per-part `DurabilityState` (via wrapped `ItemInstance`) | Part-based degradation → material drops on destruction | Item's aggregate material properties |
| **Furniture** (future) | Would extend `WorldObjectBase` or use `DroppedItemEntity` if item-based | Material-based via `MaterialId` | Break apart, drop materials/items | Material: `MaterialDef.BaseProps.StructuralStrength` |
| **Environmental** (future) | Would extend `WorldObjectBase` | Material-based via `MaterialId` | Visual destruction, terrain change | Material: `MaterialDef.BaseProps.StructuralStrength` |

### Where IDamageable Lives

In `CoreGameEngine` — it's a gameplay contract, not an item-system concept. Suggested location: `CoreGameEngine\Combat\IDamageable.cs`.

### DamageContext — What the Target Receives

The target doesn't need to know about the weapon's internal part structure. It receives a resolved damage package:

```
DamageContext
├── PhysicalDamage       → base physical damage after weapon-side resolution
├── EffectsDamage        → additional damage from weapon effects/enchantments
├── StatusEffects        → status effects to apply (fire, poison, etc.)
├── DamageDirection      → where the hit came from (for directional reactions)
├── SourceEntityId       → who/what dealt the damage
├── ImpactType           → Mining, MeleeAttack, Projectile, Environmental, etc.
```

### DamageResult — What the Target Returns

```
DamageResult
├── DamageDealt          → actual damage applied after target's resistance
├── WasDestroyed         → did the target break/die
├── TargetHardness       → fed back to weapon-side for stress/wear calculation
├── DroppedItems         → items/materials released on destruction
├── Events               → game events for logging/UI
```

### Why Not Put This on GameEntity Directly?

`GameEntity` is a class (inheritance). The damageable *state* (`Health`, `Durability`, `IsDestructible`) correctly lives there as shared fields. But the *behavior* (how to react to damage) varies per type and belongs on an interface. This keeps `GameEntity` as pure state and `IDamageable` as the behavioral contract.

### Impact on Existing AttackContext

`CombatModels.AttackContext` currently has:
```csharp
CharacterInstance Defender,
IReadOnlyList<ItemInstance> DefenderArmor
```

This needs to generalize. Options:

**Option A — Replace Defender with IDamageable** (recommended):
- `AttackContext` gets `IDamageable Target` instead of `CharacterInstance Defender`
- Character-vs-character combat still works (Character implements IDamageable)
- Mining works (ore tile implements IDamageable)
- `DefenderArmor` becomes optional (only applies when target is a character)

**Option B — Separate AttackContext from InteractionContext**:
- `AttackContext` stays character-focused for PvP
- New `InteractionContext` for general world interactions
- More type-safe but duplicates the pipeline

Recommendation: **Option A** with a discriminated target. The combat resolution pipeline is the same regardless — the only variable is how the target absorbs damage, which IDamageable encapsulates.

---

## 4. Current State Audit

### Implemented (Ready to Use)

| Component | File | Notes |
|-----------|------|-------|
| Derived Stats Service | `DerivedStatsService.cs` | Mass, CoM, inertia, complexity, handling, damage potential, speed |
| Structural Stress Service | `StructuralStressService.cs` | Full pipeline: contact → stress → tolerance → magic reinforcement → detach |
| Impact Resolver | `RandomActiveContactResolver.cs` | Deterministic contact part selection |
| Effects Engine | `EffectsEngine.cs` | Full trigger/stacking/scaling/caps |
| Effects Context Builder | `EffectsContextBuilder.cs` | Bridges derived stats → EffectsContext |
| Magical Reinforcement | `MagicalReinforcementService.cs` | Tolerance increase, lifeforce drain |
| Lifeforce Service | `LifeforceService.cs` | Drain and regeneration |
| Magic Collapse | `MagicCollapseService.cs` | Passive drain tick, collapse |
| Magic Dependency | `MagicDependencyService.cs` | Mark/clean magic-dependent joints |
| Item System Facade | `ItemSystemFacade.cs` | Thin orchestration layer |
| Validation Service | `ValidationService.cs` | Multi-scope validation pipeline |
| Hard Limits | `HardLimitsDef.cs` | All spec limits including durability multipliers |
| Material Aggregation | `MaterialAggregationService.cs` | Effective material props per part |
| Mining Damage Service | `MiningDamageService.cs` | Swing damage, interval, ore resistance |
| Mining Yield Service | `MiningYieldService.cs` | Material drop generation |
| Events System | `GameEvent.cs` | Used throughout all services |

### Partially Implemented

| Component | File | Gap |
|-----------|------|-----|
| Detachment Service | `DetachmentService.cs` | Stub — removes only named root part, no downstream walk |
| DurabilityState | `Primitives.cs` + `PartInstance.cs` | Field exists per-part, never decremented |
| StaminaState | `CharacterItemState.cs` | Record exists, not bridged to `Character` or `CharacterInstance` |
| Character bridge | `Character.cs` | No stamina fields, bridge doesn't include stamina |
| MQ/AQ in DerivedStats | `DerivedStatsService.cs` | Placeholders noted for MQ/AQ modifiers |

### Interface Only (No Implementation)

| Interface | File | Purpose |
|-----------|------|---------|
| `ICombatResolutionService` | `ICombatResolutionService.cs` | 12-step attack resolution orchestrator |
| `IStressSolver` | `IStressSolver.cs` | Higher-level stress solver for simulation |
| `IMagicFlowSolver` | `IMagicFlowSolver.cs` | Magic reinforcement flow resolution |
| `IInstabilityEngine` | `IInstabilityEngine.cs` | Instability accumulation and collapse |
| `IDetachCascadeService` | `IDetachCascadeService.cs` | Iterative cascade after detachment |

### Not Yet Designed (Addressed in This Plan)

| Concept | Decision | Phase |
|---------|----------|-------|
| `IDamageable` | Universal target contract — designed in Phase 3 | 3.1 |
| `IDurabilityService` | Per-part wear/degradation — designed in Phase 2 | 2.1 |
| `IStaminaService` | Stamina drain/regen — designed in Phase 1 | 1.2 |
| `DroppedItemEntity` | Dropped items as attackable world objects (D5) | 3.5 |
| Condition display model | Aggregate + per-part condition in DerivedStats (D7) | 2.5, 6.4, 6.5 |
| Tile MaterialId | All world objects derive hardness from materials (D3) | 3.3 |
| Monster type | Extends Character with full feature parity (D4) | Future |
| Repair system | Tool bench + field repair (D1) | Future |

---

## 5. Phase 1 — Foundation Services

> Prerequisite services that everything else depends on.

### 1.1 Add Stamina to Character Models

**Files modified:**
- `CoreGameEngine\Items\Instances\CharacterInstance.cs` — add `StaminaCurrent`, `StaminaMax`, `StaminaRegenPerSecond`
- `CoreGameEngine\Models\Character.cs` — add matching fields + update `ToItemsCharacter()` and `UpdateFromItemsCharacter()`

**Design notes:**
- `CharacterItemState.StaminaState` already exists as a record — `CharacterInstance` should store the raw fields (parallel to how lifeforce is done)
- Default values: `StaminaMax = 100.0`, `StaminaCurrent = 100.0`, `StaminaRegenPerSecond = 5.0`

### 1.2 Create IStaminaService + StaminaService

**New files:**
- `CoreGameEngine\Services\IStaminaService.cs`
- `CoreGameEngine\Services\StaminaService.cs`

**API (parallel to LifeforceService):**
```
Drain(CharacterInstance, double amount) → bool (false if insufficient)
Regenerate(CharacterInstance, double deltaSeconds)
CanAfford(CharacterInstance, double amount) → bool
```

**Design notes:**
- Stamina regen is paused during active swings (regen resumes after swing cooldown)
- Encumbrance scales regen rate via `EncumbranceDerived.StaminaRegenMultiplier` (already computed by `DerivedStatsService.ComputeEncumbrance`)

### 1.3 Implement IInstabilityEngine

**New file:** `CoreGameEngine\Items\Simulation\InstabilityEngine.cs`

**Logic:**
1. Accept `InstabilityContext` (item, contact part, added instability, fromAmplification flag)
2. Increment `item.MagicState.InstabilityLevel` by `AddedInstability`
3. Clamp to `[0, HardLimitsDef.InstabilityMax]`
4. If ≥ `InstabilityCriticalThreshold` → emit warning event
5. If ≥ `InstabilityCollapseThreshold` → trigger collapse (delegate to `MagicCollapseService`), emit collapse event
6. Return `InstabilityResult` with updated item and events

### 1.4 Complete DetachmentService (Downstream Walk)

**File modified:** `CoreGameEngine\Items\Combat\DetachmentService.cs`

**Current behavior:** Only removes the named root part  
**Required behavior:** BFS/DFS from each root part through `item.Connections`, collecting all parts reachable only via the detached subtree

**Algorithm:**
1. For each `rootPartId` in request:
   - Build set of all parts reachable from root by following connections where root is parent
   - Walk recursively: for each found child, also follow its child connections
   - Exclude any part that is also reachable from the item's surviving root (via a separate path)
2. Remove all collected parts and their connections
3. Emit events for each removed part

### 1.5 Implement IDetachCascadeService

**New file:** `CoreGameEngine\Items\Simulation\DetachCascadeService.cs`

**Logic:**
1. After initial detachment, loop:
   - Recompute stress on all remaining joints
   - For any joint where accumulated stress > new tolerance (tolerance may have changed because supporting parts were removed), trigger detachment
   - Repeat until stable or `MaxDetachCascadeIterations` reached
2. Return all detached part roots + events

**Design notes:**
- Each iteration may change the part graph, which changes tolerance calculations
- This is bounded by `HardLimitsDef.MaxDetachCascadeIterations` (safety cap)

---

## 6. Phase 2 — Durability System

> The gradual wear path — separate from stress/detachment.

### 2.1 Create IDurabilityService + DurabilityService

**New files:**
- `CoreGameEngine\Items\Combat\IDurabilityService.cs`
- `CoreGameEngine\Items\Combat\DurabilityService.cs`

**API:**
```
ApplyWear(ItemInstance item, DurabilityWearRequest request, IDefinitionStore defs) → DurabilityWearResult

DurabilityWearRequest:
  - EntityId ContactPartId        → which part was in contact
  - double ImpactSeverity         → how hard the hit was (maps from stress/damage)
  - double TargetHardness         → what was hit (ore hardness, armor hardness, etc.)
  - int ContactSelectionRoll      → for deterministic secondary wear distribution

DurabilityWearResult:
  - ItemInstance UpdatedItem
  - IReadOnlyList<EntityId> PartsReachingThreshold   → parts that crossed a condition tier
  - IReadOnlyList<EntityId> PartsBroken               → parts that reached 0
  - double OverallConditionBefore
  - double OverallConditionAfter
  - IReadOnlyList<IGameEvent> Events
```

### 2.2 Wear Calculation Logic

**Contact part (primary wear):**
```
wearRate = (ImpactSeverity × TargetHardness) / (materialDurability × mqMultiplier)
```
Where:
- `materialDurability` = effective material `Durability` property for the contact part
- `mqMultiplier` = 1.0 + (MQ / MQMax) × `MaxDurabilityMultiplierFromMQ` (from `HardLimitsDef`)
- Higher material durability → less wear per hit
- Higher MQ → less wear per hit
- Harder targets → more wear

**Secondary parts (vibration propagation):**
```
secondaryWear = contactWear × falloffFactor^(graphDistance)
```
Where:
- `graphDistance` = number of connections between contact part and the secondary part
- `falloffFactor` = 0.3 (configurable) — each hop reduces wear to 30%
- A part 1 hop away gets 30% of contact wear; 2 hops gets 9%; 3+ is negligible

**Instability amplification:**
- If `item.MagicState.InstabilityLevel > 0`: wear is multiplied by `1.0 + (instability / InstabilityMax) × 0.5`
- Unstable magic accelerates physical degradation

### 2.3 Durability → Effectiveness Scaling

When a part's durability drops, its *effective material properties* are scaled down. This naturally integrates with everything that reads material properties:

```
effectiveProperty = baseProperty × DurabilityEffectivenessCurve(part.Durability.Current01)
```

**Curve (diminishing returns, not linear):**
```
if durability >= 0.8: factor = 1.0
if durability >= 0.5: factor = 0.85 + (durability - 0.5) × 0.5     → 0.85 at 0.5, 1.0 at 0.8
if durability >= 0.2: factor = 0.60 + (durability - 0.2) × 0.833   → 0.60 at 0.2, 0.85 at 0.5
if durability >= 0.05: factor = 0.20 + (durability - 0.05) × 2.667 → 0.20 at 0.05, 0.60 at 0.2
else: factor = durability × 4.0                                      → 0.0 at 0.0, 0.20 at 0.05
```

**Where this applies:**
- `MaterialAggregationService.AggregateForPart()` — multiply effective props by durability factor
- This automatically flows through to: damage potential, joint tolerance, handling demand, everything in `DerivedStatsService`

### 2.4 Durability 0 → Part Spent → Possible Detachment

When a part reaches `Current01 ≤ 0`:
1. Emit `PART_SPENT` event
2. Mark part durability as exactly 0.0
3. Its effective material properties drop to near-zero
4. Joint tolerance for any connection involving this part drops dramatically
5. On the *next* impact, `StructuralStressService` will likely find stress > tolerance → detach naturally
6. If the spent part is the only structural part (root), mark `ItemLifecycleState = Broken`

This means we do NOT need special "durability causes detachment" logic — the existing stress system handles it automatically when tolerance drops due to degraded material properties.

### 2.5 Add Condition Aggregate to DerivedStatsService

**File modified:** `CoreGameEngine\Items\Derived\DerivedStatsService.cs`

Add to `ItemDerivedStats`:
```
double OverallCondition01    → weighted aggregate of per-part durability
string ConditionLabel        → "Pristine" / "Worn" / "Damaged" / "Critical" / "Broken"
```

**File modified:** `CoreGameEngine\Items\Derived\DerivedModels.cs` — add fields to `ItemDerivedStats` record

---

## 7. Phase 3 — Universal Target Abstraction

> Making anything in the game world attackable through a single interface.

### 3.1 Create IDamageable Interface

**New file:** `CoreGameEngine\Combat\IDamageable.cs`

```
interface IDamageable
    DamageableType Type { get; }           → Tile, Character, Furniture, EnvironmentalObject, DroppedItem
    float Hardness { get; }                → resistance multiplier (fed back to weapon stress/wear)
    bool IsDestructible { get; }           → can it receive damage
    float CurrentDurability { get; }       → current HP/durability
    float MaxDurability { get; }           → maximum HP/durability
    DamageResult ReceiveDamage(DamageContext ctx)    → apply damage, return result
```

### 3.2 Create DamageContext and DamageResult Models

**New file:** `CoreGameEngine\Combat\DamageModels.cs`

```
enum DamageableType { Tile, Character, Furniture, Environmental, DroppedItem }
enum ImpactType { Mining, MeleeAttack, Projectile, Environmental, Magic }

record DamageContext(
    double PhysicalDamage,
    double EffectsDamage,
    IReadOnlyList<StatusEffectInstance> StatusEffects,
    float DamageDirectionX, float DamageDirectionY,
    EntityId SourceEntityId,
    ImpactType ImpactType)

record DamageResult(
    double DamageDealt,
    bool WasDestroyed,
    float TargetHardness,                           → fed back for weapon wear
    IReadOnlyList<MaterialStack>? DroppedMaterials,  → optional drops
    IReadOnlyList<IGameEvent> Events)
```

### 3.3 Implement IDamageable on Tile

**File modified:** `CoreGameEngine\WorldObjects\Tile.cs`

- `Tile` implements `IDamageable`
- Add `DefinitionId? MaterialId` property — links tile to its material definition
- `Hardness` derived from `MaterialDef.BaseProps.StructuralStrength` via the definition store (everything is made of materials)
- Fallback: if `MaterialId` is null, use a default hardness derived from `TileType`
- `ReceiveDamage()` replaces the inline logic currently in `GameSessionController.TryAttackAt`
- Tile-specific destruction behavior (convert to floor, expose layer, etc.) moves into `Tile.ReceiveDamage()` or a delegate/handler

**Design consideration:** Tile destruction currently involves `GameSessionController` state (tile maps, layer exposure, distance field rebuild). The `ReceiveDamage` method can return a `DamageResult` with `WasDestroyed = true`, and the controller handles the map-level side effects. This keeps `Tile` free of controller dependencies.

**Tile generation note:** Tile generation/loading must populate `MaterialId`. Ore tiles likely already have material context; structural tiles (walls, floors) need a default material assigned based on their type/biome.

### 3.4 Implement IDamageable on Character

**File modified:** `CoreGameEngine\Models\Character.cs`

- `Character` implements `IDamageable`
- `Hardness` derived from equipped armor (via `DerivedStatsService`)
- `ReceiveDamage()` applies damage to Health (armor reduces incoming via its own material properties)
- Death triggers on `Health <= 0`
- Since `Monster` will extend `Character` (Decision D4), this implementation is shared. Monsters inherit the full IDamageable behavior and can override destruction (death/loot/XP).

### 3.5 Create DroppedItemEntity (Dropped Items as Targets)

**New file:** `CoreGameEngine\WorldObjects\DroppedItemEntity.cs`

- Extends `WorldObjectBase` (spatial presence in the world)
- Contains `ItemInstance` reference (the actual item with full per-part state)
- Implements `IDamageable`:
  - `Hardness` → derived from the item's aggregate effective material properties (via `MaterialAggregationService`)
  - `CurrentDurability` → maps to the item's overall condition aggregate (from `DerivedStatsService`)
  - `ReceiveDamage()` → delegates to `IDurabilityService.ApplyWear()` and `IStructuralStressService.ApplyImpact()` on the wrapped `ItemInstance`
  - On destruction (critical structural parts reach 0) → item is destroyed, drops constituent materials as `MaterialStack` entries
- This means anything in the world can be attacked — dropped weapons, placed furniture (if modelled as items), etc.

### 3.6 Create Base for Future Destructible Objects (Optional Convenience)

**New file (future, not blocking):** `CoreGameEngine\WorldObjects\DestructibleObject.cs`

A convenience base class for simple destructible world objects (furniture, barrels, crates) that:
- Extends `WorldObjectBase`
- Carries a `DefinitionId MaterialId` (everything is made of materials)
- Provides a default `IDamageable` implementation using `GameEntity.Durability` + material hardness
- Subclasses override `OnDestroyed()` for specific behavior (drop items, spawn particles, etc.)

Not needed immediately but the architecture supports it cleanly. First concrete use will be when furniture is added.

### 3.7 Refactor TryAttackAt to Use IDamageable

**File modified:** `CoreGameEngine\Gameplay\GameSessionController.cs`

Current `TryAttackAt(int tx, int ty, float damage)` becomes:
1. Look up the entity at (tx, ty) — could be a Tile, DroppedItemEntity, Character/Monster, or future type
2. Cast to `IDamageable` (all attackable things implement it)
3. Build `DamageContext` from the resolved weapon output
4. Call `target.ReceiveDamage(ctx)`
5. Handle `DamageResult` (map updates, drops, events)

The method signature stays the same externally but internally uses the universal path. Future targets (furniture, monsters, dropped items at a position) go through the same flow.

**Entity lookup:** Currently only tiles exist at grid positions. When monsters/furniture are added, the lookup needs to check all entity types at the position. This suggests a simple spatial query: "what damageable things are at (tx, ty)?" — could be a method on `GameSessionController` or a future `IWorldQuery` service.

### 3.7 Generalize AttackContext

**File modified:** `CoreGameEngine\Items\Simulation\CombatModels.cs`

**Current:**
```csharp
AttackContext(
    ...
    CharacterInstance Defender,
    IReadOnlyList<ItemInstance> DefenderArmor,
    ...)
```

**Proposed:**
```csharp
AttackContext(
    ...
    IDamageable Target,
    CharacterInstance? TargetCharacter,       → null for non-character targets
    IReadOnlyList<ItemInstance>? TargetArmor, → null for non-character targets
    ...)
```

This is backwards-compatible: character-vs-character combat populates both `Target` and `TargetCharacter`; mining/furniture attacks only populate `Target`.

---

## 8. Phase 4 — Combat Resolution Pipeline

> The single orchestrator that all interactions share.

### 4.1 Implement CombatResolutionService

**New file:** `CoreGameEngine\Items\Simulation\CombatResolutionService.cs`

Implements `ICombatResolutionService`. The 12-step resolution order (from spec):

```
Step  1: Validate preconditions (handling ratio, stamina, weapon not broken)
Step  2: Consume stamina (via IStaminaService)
Step  3: Select active contact point (via IImpactResolver)
Step  4: Compute base physical damage (via IDerivedStatsService)
Step  5: Apply strike intensity scaling
Step  6: Apply magical amplification (via IMagicFlowSolver — stub initially)
Step  7: Apply weapon effects (via IEffectsEngine with TriggerType.OnImpact)
Step  8: Resolve target damage (via IDamageable.ReceiveDamage)
Step  9: Apply weapon impact stress (via IStructuralStressService using target hardness from DamageResult)
Step 10: Apply weapon durability wear (via IDurabilityService using target hardness)
Step 11: Apply instability change (via IInstabilityEngine)
Step 12: Check cascade (via IDetachCascadeService if any joint failed in step 9)
```

**Returns:** `AttackResult` with full breakdown of what happened on both sides.

### 4.2 Implement IStressSolver (Wrapper)

**New file:** `CoreGameEngine\Items\Simulation\StressSolver.cs`

Thin wrapper that bridges `StressSolveContext` → `ImpactRequest` → `StructuralStressService.ApplyImpact()`. May be folded directly into `CombatResolutionService` if the indirection adds no value.

**Decision point:** If `StressSolver` only transforms context and delegates, skip the separate class and inline the logic in `CombatResolutionService`.

### 4.3 Implement IMagicFlowSolver (Minimal Stub)

**New file:** `CoreGameEngine\Items\Simulation\MagicFlowSolver.cs`

**Initial implementation:**
- Computes amplification magnitude from active amplifier nodes on the weapon
- Returns 0 amplification if no amplifiers exist
- Returns lifeforce cost proportional to amplification magnitude
- Full magic flow topology (node-based energy routing) deferred to later

### 4.4 Update IItemSystemFacade

**File modified:** `CoreGameEngine\Items\Facade\IItemSystemFacade.cs`

Add:
```
// Combat resolution (universal)
AttackResult ResolveAttack(AttackContext ctx, IDefinitionStore defs, IValidationService validation);

// Durability
DurabilityWearResult ApplyDurabilityWear(ItemInstance item, DurabilityWearRequest request, IDefinitionStore defs);

// Stamina (if facade is the right home — alternatively keep on character services)
bool DrainStamina(CharacterInstance character, double amount);
void RegenerateStamina(CharacterInstance character, double deltaSeconds);
```

**File modified:** `CoreGameEngine\Items\Facade\ItemSystemFacade.cs` — wire new services

---

## 9. Phase 5 — Mining Orchestrator

> Wire the full pipeline into the existing mining flow.

### 5.1 Create MiningSwingOrchestrator

**New files:**
- `CoreGameEngine\Services\IMiningSwingOrchestrator.cs`
- `CoreGameEngine\Services\MiningSwingOrchestrator.cs`
- `CoreGameEngine\Services\MiningSwingModels.cs`

**Per-swing flow:**
1. **Precondition checks:**
   - Weapon equipped and not `Broken`?
   - Handling ratio ≥ `MinHandlingRatioToInitiateAttack`?
   - Sufficient stamina?
2. **Stamina drain** (via `IStaminaService`)
   - Cost = `baseCost × (1 + complexityPenalty) × encumbranceMultiplier × handlingRatioPenalty`
3. **Compute swing damage** (via `MiningDamageService.ComputeSwingDamage`)
4. **Apply weapon effects** (via `IEffectsEngine` with `TriggerType.OnImpact`)
   - Modify damage with `DamageModifierDelta`
   - Apply `StaminaDelta` and `LifeforceDelta` to character
5. **Compute ore resistance** (via `MiningDamageService.ComputeOreResistance`)
6. **Apply weapon stress** (via `IStructuralStressService.ApplyImpact`)
   - Target hardness = `MiningDamageService.GetOreHardness(materialId)`
7. **Apply weapon durability wear** (via `IDurabilityService.ApplyWear`)
   - Target hardness from ore; impact severity from step 3
8. **Apply instability** (via `IInstabilityEngine`) — if weapon has magic components
9. **Check cascade** (via `IDetachCascadeService`) — if any joint failed in step 6
10. **Magic passive tick** (via `IItemSystemFacade.TickMagic`) — if weapon is magic-dependent
11. **Return `MiningSwingResult`:**
    - Effective damage (after effects, ore resistance)
    - Stamina cost
    - Lifeforce drained
    - Weapon condition change
    - Weapon broken flag
    - Parts detached (if any)
    - Events list

### 5.2 Integrate MQ/AQ into DerivedStatsService

**File modified:** `CoreGameEngine\Items\Derived\DerivedStatsService.cs`

Apply the quality multipliers already defined in `HardLimitsDef`:
- MQ → effective structural strength (capped by `MaxStrengthMultiplierFromMQ`)
- MQ → effective durability (capped by `MaxDurabilityMultiplierFromMQ`)
- MQ → effective conductivity (capped by `MaxConductivityMultiplierFromMQ`)
- MQ → density reduction (capped by `MaxDensityReductionFromMQ`)
- AQ → handling demand reduction (capped by `MaxHandlingDemandReductionFromAQ`)
- AQ → anchor tolerance bonus (capped by `MaxAnchorToleranceMultiplierFromAQ`)
- AQ → reinforcement drain reduction (capped by `MaxReinforcementDrainReductionFromAQ`)
- AQ → edge precision bonus to damage (capped by `MaxEdgePrecisionBonusFromAQ`)

Use diminishing returns curve: `modifier = cap × (1 - e^(-quality / qualityMax × scaleFactor))`

### 5.3 Wire Encumbrance into Mining

**Integration point:** `MiningSwingOrchestrator` computes `EncumbranceDerived` before each swing.
- `StaminaRegenMultiplier` → modulates stamina regen rate
- `encumbranceRatio` → additional stamina cost scaling on swings
- `MovementSpeedMultiplier` → optionally modulate swing interval

---

## 10. Phase 6 — GraphicsEngine Integration & HUD

> Connect everything to the scene and display.  
> *Note: Only `RandomDungeonFighter.GraphicsEngine` is modified, per project guidelines.*

### 6.1 Wire MiningSwingOrchestrator to DungeonGameScene

**File modified:** `GraphicsEngine\Scenes\DungeonGameScene.cs`

Replace the current `ResolveMiningSwing()` → `TryDigVoxelAt()` → `HandleMineResult()` chain:

1. Call `MiningSwingOrchestrator.ExecuteSwing(...)` → get `MiningSwingResult`
2. If blocked (stamina, handling, broken weapon): show floating text, skip
3. If succeeded: pass effective damage to `TryDigVoxelAt` / `TryDigSurfaceTile`
4. Handle weapon events (durability warning, part detached, weapon broken)
5. Update character stamina/lifeforce from result
6. Call existing `HandleMineResult()` for voxel HP display + material deposit

### 6.2 Update Branch 3 (Non-Mining Attack) to Use Combat Resolution

**File modified:** `GraphicsEngine\Scenes\DungeonGameScene.cs`

Replace flat `BaseDamage` path (lines 393–411):
1. Build `AttackContext` with `IDamageable` target (tile at cursor)
2. Call `ICombatResolutionService.ResolveAttack()`
3. Handle `AttackResult` — apply tile damage, weapon updates, events

### 6.3 Add Stamina HUD Element

- Display stamina bar alongside existing health/lifeforce
- Show floating text on "Insufficient Stamina"
- Visual warning at low stamina

### 6.4 Add Weapon Condition HUD Indicator

- Display overall condition (from `DerivedStatsService` aggregate)
- Color-coded: green → yellow → orange → red
- Flash on threshold crossings (Worn → Damaged → Critical)
- "Weapon Broken!" floating text on breakage

### 6.5 Add Per-Part Condition Inspect View

- On weapon inspect/hover: show per-part durability bars for each part in the item
- Color-coded per-part: matches the same tier colors as overall (green/yellow/orange/red)
- Part type indicators (Structural/Finishing/Augment icons or labels)
- Contact parts highlighted differently (they wear fastest — player needs to see which parts are degrading)
- Shows part name, material, and condition tier label

---

## 11. Phase 7 — Polish & Tuning

### 7.1 Tune Stamina Economy

| Parameter | Suggested Starting Value | Notes |
|-----------|------------------------|-------|
| Base stamina cost per swing | 8.0 | Light tool, no encumbrance |
| Complexity multiplier | 1.0 + complexity × 0.1 | 10-part weapon costs ~2× |
| Handling penalty | 1.0 / max(handlingRatio, 0.3) | Poor handling triples cost |
| Encumbrance scaling | 1.0 + encumbranceRatio × 0.5 | Full load adds 50% |
| Regen rate | 5.0/sec base | Paused during swing cooldown |

### 7.2 Tune Durability Economy

| Parameter | Suggested Starting Value | Notes |
|-----------|------------------------|-------|
| Base wear per swing | 0.001 (0.1% per hit) | ~1000 swings at full durability |
| Ore hardness multiplier | 0.5 – 3.0 | Soft stone = 0.5, diamond = 3.0 |
| Material durability divisor | material.Durability | Higher = less wear |
| MQ multiplier | 1.0 + (MQ/1000) × MaxDurabilityMultiplierFromMQ | |
| Vibration falloff | 0.3 per hop | Parts 2 hops away take 9% wear |

### 7.3 Tune Stress/Breakage Thresholds

| Scenario | Expected Behavior |
|----------|------------------|
| Iron pickaxe + soft stone | No stress concerns, very slow durability loss |
| Iron pickaxe + diamond ore | Moderate stress, fast durability loss |
| Wooden pickaxe + granite | High stress risk, very fast durability loss |
| Magic-reinforced pickaxe + anything | Stress offset by reinforcement, lifeforce drains |
| Pristine weapon vs degraded weapon | Same ore, degraded weapon breaks faster (lower tolerance) |

### 7.4 Mining-Specific Feedback Events

| Event | Trigger | UI Response |
|-------|---------|-------------|
| `STAMINA_INSUFFICIENT` | Swing blocked | "Too exhausted!" floating text |
| `HANDLING_TOO_LOW` | Swing blocked | "Can't control this weapon!" floating text |
| `DURABILITY_THRESHOLD` | Part crosses tier | Brief flash on weapon HUD |
| `PART_SPENT` | Part hits 0 durability | "Blade dulled!" style message |
| `WEAPON_BROKEN` | Item lifecycle → Broken | Full screen notification + sound |
| `JOINT_FAILED` | Stress exceeds tolerance | "Part detached!" + physics debris |
| `MAGIC_EXHAUSTED` | Lifeforce depleted on magic tool | "Magic fading!" + visual effect |
| `CASCADE_TRIGGERED` | Multiple parts detach | Extended debris effect |

---

## 12. Dependency Graph

```
Phase 1.1 (Stamina Models) ─────────────────────────────────┐
Phase 1.2 (StaminaService) ─────────────────────────────────┤
Phase 1.3 (InstabilityEngine) ──────────────────────────────┤
Phase 1.4 (DetachmentService Fix) ──────────────────────────┤
Phase 1.5 (DetachCascadeService) ───────────────────────────┤
                                                             │
Phase 2.1 (IDurabilityService + DurabilityService) ─────────┤
Phase 2.2 (Wear calculation logic) ─────────────────────────┤
Phase 2.3 (Durability → effectiveness in MaterialAggregation)┤
Phase 2.4 (Spent part → natural detach) ────────────────────┤
Phase 2.5 (Condition aggregate in DerivedStats) ────────────┤
                                                             │
Phase 3.1 (IDamageable interface) ──────────────────────────┤
Phase 3.2 (DamageContext / DamageResult models) ────────────┤
Phase 3.3 (IDamageable on Tile + MaterialId) ───────────────┤
Phase 3.4 (IDamageable on Character) ──────────────────────┤
Phase 3.5 (DroppedItemEntity + IDamageable adapter) ────────┤
Phase 3.7 (Refactor TryAttackAt) ──────────────────────────┤
Phase 3.8 (Generalize AttackContext) ──────────────────────┤
                                                             │
                                                             ▼
Phase 4.1 (CombatResolutionService) ────────────────────────┤
Phase 4.2 (StressSolver wrapper) ───────────────────────────┤
Phase 4.3 (MagicFlowSolver stub) ──────────────────────────┤
Phase 4.4 (Update Facade) ─────────────────────────────────┤
                                                             │
                                                             ▼
Phase 5.1 (MiningSwingOrchestrator) ────────────────────────┤
Phase 5.2 (MQ/AQ in DerivedStats) ─────────────────────────┤
Phase 5.3 (Encumbrance in Mining) ─────────────────────────┤
                                                             │
                                                             ▼
Phase 6.1 (Mining scene integration) ──────────────────────┤
Phase 6.2 (Attack scene integration) ──────────────────────┤
Phase 6.3 (Stamina HUD) ──────────────────────────────────┤
Phase 6.4 (Weapon condition HUD) ─────────────────────────┤
Phase 6.5 (Per-part condition inspect) ────────────────────┤
                                                             │
                                                             ▼
                                                        Phase 7 (Tuning)
```

### Parallelization Opportunities

These can be developed **in parallel** since they have no mutual dependencies:
- Phase 1 (all sub-steps are independent of each other)
- Phase 2 and Phase 3 (durability system and target abstraction are independent)
- Phase 5.2 (MQ/AQ) can run alongside Phase 5.1

**Sequential gates:**
- Phase 4 requires Phases 1 + 2 + 3
- Phase 5 requires Phase 4
- Phase 6 requires Phase 5
- Phase 7 requires Phase 6

---

## 13. File Inventory

### New Files

| File | Phase | Purpose |
|------|-------|---------|
| `CoreGameEngine\Services\IStaminaService.cs` | 1.2 | Stamina drain/regen interface |
| `CoreGameEngine\Services\StaminaService.cs` | 1.2 | Stamina implementation |
| `CoreGameEngine\Items\Simulation\InstabilityEngine.cs` | 1.3 | Instability accumulation + collapse |
| `CoreGameEngine\Items\Simulation\DetachCascadeService.cs` | 1.5 | Iterative cascade resolution |
| `CoreGameEngine\Items\Combat\IDurabilityService.cs` | 2.1 | Durability wear interface |
| `CoreGameEngine\Items\Combat\DurabilityService.cs` | 2.1 | Durability wear implementation |
| `CoreGameEngine\Items\Combat\DurabilityModels.cs` | 2.1 | DurabilityWearRequest/Result records |
| `CoreGameEngine\Combat\IDamageable.cs` | 3.1 | Universal target contract |
| `CoreGameEngine\Combat\DamageModels.cs` | 3.2 | DamageContext, DamageResult, enums |
| `CoreGameEngine\WorldObjects\DroppedItemEntity.cs` | 3.5 | Dropped item world presence + IDamageable adapter |
| `CoreGameEngine\Items\Simulation\CombatResolutionService.cs` | 4.1 | 12-step orchestrator |
| `CoreGameEngine\Items\Simulation\StressSolver.cs` | 4.2 | Thin wrapper around StructuralStressService |
| `CoreGameEngine\Items\Simulation\MagicFlowSolver.cs` | 4.3 | Minimal magic amplification |
| `CoreGameEngine\Services\IMiningSwingOrchestrator.cs` | 5.1 | Mining orchestrator interface |
| `CoreGameEngine\Services\MiningSwingOrchestrator.cs` | 5.1 | Full mining swing pipeline |
| `CoreGameEngine\Services\MiningSwingModels.cs` | 5.1 | MiningSwingResult etc. |

### New Files (Future — Not Blocking Current Plan)

| File | Purpose |
|------|---------|
| `CoreGameEngine\Services\IRepairService.cs` | Repair interface (tool bench + field modes) |
| `CoreGameEngine\Services\RepairService.cs` | Repair implementation |
| `CoreGameEngine\Services\RepairModels.cs` | RepairRequest/Result records |
| `CoreGameEngine\Models\Monster.cs` | Monster extends Character with AI/loot/spawn |
| `CoreGameEngine\WorldObjects\DestructibleObject.cs` | Base for simple destructible world objects (furniture, barrels) |

### Modified Files

| File | Phase(s) | Changes |
|------|----------|---------|
| `CoreGameEngine\Items\Instances\CharacterInstance.cs` | 1.1 | Add stamina fields |
| `CoreGameEngine\Models\Character.cs` | 1.1, 3.4 | Add stamina fields + bridge; implement IDamageable |
| `CoreGameEngine\Items\Combat\DetachmentService.cs` | 1.4 | Fix downstream walk (BFS/DFS) |
| `CoreGameEngine\Items\Materials\MaterialAggregationService.cs` | 2.3 | Scale effective props by durability (Decision D2) |
| `CoreGameEngine\Items\Derived\DerivedModels.cs` | 2.5 | Add OverallCondition01, ConditionLabel |
| `CoreGameEngine\Items\Derived\DerivedStatsService.cs` | 2.5, 5.2 | Add condition aggregate; MQ/AQ modifiers |
| `CoreGameEngine\WorldObjects\Tile.cs` | 3.3 | Implement IDamageable; add `DefinitionId? MaterialId` (Decision D3) |
| `CoreGameEngine\Items\Simulation\CombatModels.cs` | 3.8 | Generalize AttackContext target to IDamageable |
| `CoreGameEngine\Gameplay\GameSessionController.cs` | 3.7 | Refactor TryAttackAt to use IDamageable |
| `CoreGameEngine\Items\Facade\IItemSystemFacade.cs` | 4.4 | Add ResolveAttack, ApplyDurabilityWear |
| `CoreGameEngine\Items\Facade\ItemSystemFacade.cs` | 4.4 | Wire new services |
| `GraphicsEngine\Scenes\DungeonGameScene.cs` | 6.1, 6.2 | Wire orchestrator, update attack path |

### Unchanged Files (Confirmed Stable)

These existing services need NO modifications:
- `StructuralStressService.cs` — already computes tolerance from effective material props (durability scaling flows through automatically via MaterialAggregation)
- `EffectsEngine.cs` — already returns `StaminaDelta` in `EffectsResult`
- `EffectsContextBuilder.cs` — already builds full context
- `MagicalReinforcementService.cs` — already fully functional
- `LifeforceService.cs` — already fully functional
- `MagicCollapseService.cs` — already fully functional
- `MagicDependencyService.cs` — already fully functional
- `RandomActiveContactResolver.cs` — already fully functional
- `MiningDamageService.cs` — continues to provide base calculations (orchestrator wraps it)
- `MiningYieldService.cs` — unchanged (yield is independent of combat resolution)
- `ValidationService.cs` — unchanged
- `HardLimitsDef.cs` — all needed caps already defined
- All Nez-master files (per project guidelines)

---

## 14. Design Decisions (Resolved)

> All questions resolved — decisions locked in and reflected throughout the plan.

### D1: Repair System → **Both: Tool Bench + Field Repair**
- **Tool bench repair** (out-of-dungeon): Full restoration at a crafting bench, costs materials. This is the primary repair path.
- **Field repair** (in-dungeon): Simplified repair using character skills + inventory materials. Partial restoration only — cannot fully restore, but enough to keep going.
- **Impact:** Will need `IRepairService` with two modes. Field repair quality capped by character's crafting skill. Not blocking any current phase — repair is a separate feature to implement after the core durability loop is in place.
- **New files (future):** `CoreGameEngine\Services\IRepairService.cs`, `CoreGameEngine\Services\RepairService.cs`, `CoreGameEngine\Services\RepairModels.cs`

### D2: Durability Scaling Entry Point → **MaterialAggregationService (Option A)**
- Durability factors into effective material properties inside `MaterialAggregationService.AggregateForPart()`.
- All downstream consumers (stress tolerance, damage potential, handling demand, everything in `DerivedStatsService`) automatically see degraded values.
- No special "if degraded" branches needed anywhere — the physics just work with reduced material properties.

### D3: Tile/World Object Hardness Source → **Material-Based (Everything is Made of Materials)**
- Every world object's hardness derives from the material it's made of. A floor is stone, a table is wood, a wall is granite — hardness comes from `MaterialDef.BaseProps.StructuralStrength` (or a derived hardness property).
- **Impact on Tile:** `Tile` needs a `MaterialId` field (or `DefinitionId`) linking it to a `MaterialDef`. This may already be partially present for ore tiles — needs to be universal.
- **Impact on future objects:** Furniture, environmental objects, etc. all carry a material reference. Their `IDamageable.Hardness` is derived from that material.
- This means the weapon wear system is fully consistent: hitting granite wears more than hitting wood, regardless of whether it's a wall, a floor, or a table.

### D4: Monster Entity Type → **Extend Character (Option B)**
- Monsters extend `Character` and have all the same features: stats, equipment, inventory, lifeforce, stamina, skills.
- Monster-specific functionality (AI, aggro, spawn behavior, loot tables) is added on top via a `Monster` subclass.
- Monsters implement `IDamageable` through the same path as `Character` — the implementation is shared.
- This means monsters can equip weapons, wear armor, use items, and be affected by the full combat resolution pipeline identically to players.
- **Impact on hierarchy:** `Character : GameEntity` stays as-is. New `Monster : Character` adds monster-specific fields. Both implement `IDamageable`.

### D5: Dropped Item Interaction → **Yes, Full Per-Part Durability (Option A)**
- Dropped `ItemInstance` objects in the world can be attacked and damaged using the full per-part durability system.
- **Anything in the world can be attacked** — this is a core design principle.
- **Impact:** Need a `DroppedItemEntity` (extends `WorldObjectBase`) that wraps an `ItemInstance` and implements `IDamageable`. The `IDamageable.ReceiveDamage()` delegates to `IDurabilityService.ApplyWear()` and `IStructuralStressService.ApplyImpact()` on the wrapped item.
- When durability reaches 0 on critical parts → item is destroyed, drops constituent materials.
- **New files:** `CoreGameEngine\WorldObjects\DroppedItemEntity.cs` (Phase 3.5)

### D6: StressSolver → **Thin Wrapper (Option A)**
- `IStressSolver` implemented as a thin wrapper that bridges `StressSolveContext` → `ImpactRequest` → `StructuralStressService.ApplyImpact()`.
- Keeps `CombatResolutionService` clean by depending on the higher-level `IStressSolver` interface rather than directly on `IStructuralStressService`.
- If the wrapper proves to add no value beyond context transformation during implementation, it can be collapsed — but start with the abstraction.

### D7: Condition Display → **Both: Overall Always Visible + Per-Part on Inspect (Option C)**
- **HUD (always visible):** Aggregated overall weapon condition as a color-coded bar/label (Pristine → Worn → Damaged → Critical → Broken)
- **Inspect/Tooltip (on hover):** Per-part durability bars showing each part's individual condition. Contact parts (blade, head) highlighted differently from structural (handle) and augment parts.
- **Implementation:** Phase 6.4 for the HUD aggregate, Phase 6.5 for per-part inspect (not optional — both are required).

---

## 15. Implications of Decisions on Plan

> These decisions create additional work items and modify existing phases.

### From D3 (Material-Based Hardness): Add MaterialId to Tile

**Phase 3.3 addition:** When implementing `IDamageable` on `Tile`, also add:
- `DefinitionId? MaterialId` property to `Tile`
- `IDamageable.Hardness` reads from `MaterialDef.BaseProps.StructuralStrength` via the definition store
- Tile generation/loading must populate `MaterialId` (ore tiles likely already have this; structural tiles need it added)
- Fallback: if `MaterialId` is null, use a default hardness based on `TileType`

### From D4 (Monster extends Character): Shared IDamageable Implementation

**Phase 3.4 update:** The `IDamageable` implementation on `Character` automatically applies to `Monster` via inheritance. Monster-specific destruction behavior (death, loot drop, XP) overrides the base destruction handler.

**New file (future, not blocking):** `CoreGameEngine\Models\Monster.cs` — extends `Character` with:
- AI behavior references
- Aggro/threat system
- Loot table reference
- Spawn/respawn configuration
- Override `OnDefeated()` for monster-specific death behavior

### From D5 (Dropped Items Attackable): DroppedItemEntity

**Phase 3.5 (new sub-phase):**

**New file:** `CoreGameEngine\WorldObjects\DroppedItemEntity.cs`
- Extends `WorldObjectBase` (spatial presence in the world)
- Contains `ItemInstance` reference (the actual item with per-part state)
- Implements `IDamageable`:
  - `Hardness` → derived from the item's aggregate material properties
  - `CurrentDurability` → maps to item's overall condition aggregate
  - `ReceiveDamage()` → delegates to `IDurabilityService` + `IStructuralStressService` on the wrapped item
  - `OnDestroyed()` → item is destroyed, drops constituent materials as `MaterialStack` entries

### From D7 (Both Display Modes): Phase 6.5 is Required

**Phase 6.5 update:** Per-part condition tooltip is **required**, not optional. This includes:
- Per-part durability bars on weapon inspect UI
- Color-coded per-part: matches the same tier colors as overall (green/yellow/orange/red)
- Part type indicators (Structural/Finishing/Augment icons or labels)
- Contact parts highlighted (they wear fastest — player should see which parts are degrading)

### Updated File Inventory (Additions from Decisions)

| File | Phase | Purpose |
|------|-------|---------|
| `CoreGameEngine\WorldObjects\DroppedItemEntity.cs` | 3.5 | Dropped item world presence + IDamageable adapter |
| `CoreGameEngine\Services\IRepairService.cs` | Future | Repair interface (bench + field modes) |
| `CoreGameEngine\Services\RepairService.cs` | Future | Repair implementation |
| `CoreGameEngine\Services\RepairModels.cs` | Future | RepairRequest/Result records |
| `CoreGameEngine\Models\Monster.cs` | Future | Monster extends Character |

### Updated Modified Files (Additions from Decisions)

| File | Phase | Additional Change |
|------|-------|-------------------|
| `CoreGameEngine\WorldObjects\Tile.cs` | 3.3 | Add `DefinitionId? MaterialId` property |
| `CoreGameEngine\Items\Simulation\StressSolver.cs` | 4.2 | Implement as thin wrapper (confirmed, not optional) |

---

*Last updated: Design decisions resolved — no implementation performed*
