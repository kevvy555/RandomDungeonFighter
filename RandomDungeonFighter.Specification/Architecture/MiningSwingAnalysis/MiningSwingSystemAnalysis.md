# Mining Swing System Analysis

## Overview

The mining swing system is a complex multi-layer architecture that orchestrates weapon swings across the GraphicsEngine (presentation & input) and CoreGameEngine (game logic). The system handles:
- Mouse input routing and contact detection
- Underground vs. surface mining modes
- Weapon validation and stamina costs
- Damage calculation and ore resistance
- Weapon durability tracking and part detachment
- Visual feedback and animations
- Resource yields

## Architecture Layer Separation

### GraphicsEngine (Presentation & Input Layer)

**DungeonInteractionController**
- Entry point for all mouse world interactions
- Routes clicks based on game mode (underground/surface/free-roam)
- Prevents HUD-blocked interactions
- Applies door-click cooldown to prevent accidental swings

**MiningSwingHandler**
- Orchestrates mining swing presentation and execution
- Prepares swing context (weapon, character, stats)
- Handles both underground and surface mining flows
- Manages underground mining session lifecycle
- Contacts CoreGameEngine orchestrator for damage/stress application
- Collects tile impacts via OBB casting
- Spawns dropped parts and shows floating text feedback
- Manages sound effects

### CoreGameEngine (Game Logic Layer)

**IMiningSwingOrchestrator / MiningSwingOrchestrator**
- Validates swing preconditions (weapon not broken, handling sufficient)
- Drains stamina based on weapon complexity, handling demand, and encumbrance
- Computes raw swing damage via MiningDamageService
- Applies weapon effects (OnImpact triggers)
- Processes weapon stress via WeaponImpactPipeline
- Tracks part detachment and durability degradation
- Returns structured MiningSwingResult with events

**MiningDamageService**
- Calculates ore resistance from material properties (density, structural strength, durability)
- Computes swing damage based on weapon stats and wielder strength
- Accounts for injury strength multipliers
- Resolves ore hardness for weapon stress calculations

**MiningYieldService**
- Converts successful MineVoxelResult into ResourceChunkEntity
- Computes purity and yield factors deterministically from position
- Creates physical chunks with correct mass and dimensions

**WeaponImpactPipeline**
- Applies stress to weapon parts during impact
- Checks breakage thresholds
- Tracks cumulative durability wear
- Triggers part detachment when thresholds exceeded
- Generates instability and cascade events

## Data Flow - Complete Mining Swing Execution

### Phase 1: Input Processing (GraphicsEngine)

```
MouseInput (Left Click)
    ↓
DungeonInteractionController.ProcessMouseInteractions()
    ├─ Checks game mode (underground/surface/free-roam)
    ├─ Validates mouse not over HUD
    ├─ Routes to appropriate handler
    └─ Calls MiningSwingHandler.ProcessDigSwing()
```

### Phase 2: Swing Preparation (GraphicsEngine)

```
MiningSwingHandler.ProcessDigSwing()
    ↓
PrepareSwingContext()
    ├─ Resolve wielded weapon from character inventory
    ├─ Get character stats (strength, injury modifiers)
    ├─ Get creature stats (stamina, lifeforce)
    ├─ Compute grip style from weapon/hand configuration
    └─ Return SwingContext struct
```

### Phase 3a: Surface Mining (GraphicsEngine - Immediate)

```
SURFACE MODE (immediate execution):
    ↓
CollectMiningContacts()
    ├─ Get target hover tile position
    ├─ Cast weapon OBB from player position/facing
    ├─ Test OBB against world tiles
    ├─ Collect impact points and contact data
    └─ Return contact list with impact positions
    ↓
ExecuteOrchestratedSwing() [→ Phase 4]
    ↓
ApplyDigDamageToContacts()
    └─ Apply distributed damage to all contacted tiles
```

### Phase 3b: Underground Mining (GraphicsEngine - Per-Frame)

```
UNDERGROUND MODE (animation-driven):
    ↓
StartUndergroundMiningSwing()
    ├─ Create UndergroundMiningSwingSession
    ├─ Activate limb animation
    ├─ Emit MiningLimbSwingStarted callback
    └─ Play swing sound
    ↓
TickUndergroundMiningSwing() [called each frame]
    ├─ Check if limb animation still active
    ├─ Check if we've already resolved damage
    ├─ Sample normalized animation time
    ├─ Collect weapon OBB contacts from animation pose
    ├─ On first hit detected:
    │   ├─ Mark session as Recovering phase
    │   ├─ Interrupt animation
    │   └─ Proceed to Phase 4
    └─ Return early if no hit yet
```

### Phase 4: Core Swing Execution (CoreGameEngine)

```
ExecuteOrchestratedSwing()
    ├─ Get ore resistance for target material
    ├─ Create MiningSwingRequest with:
    │   ├─ Wielder stats
    │   ├─ Weapon instance
    │   ├─ Material ID and hardness
    │   ├─ Injury strength multiplier
    │   ├─ Forced contact part (if any)
    │   └─ Timestamp
    │
    └─ Call IMiningSwingOrchestrator.ExecuteSwing(request)
        ↓
        MiningSwingOrchestrator.ExecuteSwing()
        
        [4.1] Precondition Validation
            ├─ Check weapon.LifecycleState != Broken
            ├─ Compute handling ratio (wielder.Strength / weapon.HandlingDemand)
            ├─ Verify handling ratio >= MinHandlingRatioToInitiateAttack
            └─ Return BlockReason if failed
        
        [4.2] Stamina Drain
            ├─ Compute penalties:
            │   ├─ Complexity penalty: 1.0 + stats.ComplexityScore * scale
            │   ├─ Handling penalty: 1.0 / max(MinCap, handlingRatio)
            │   └─ Encumbrance penalty: 1.0 + encumbrance.Ratio * scale
            ├─ Base cost = BaseStaminaCostPerSwing * penalties
            ├─ Apply drain zone multiplier
            └─ Update wielder.StaminaCurrent
        
        [4.3] Contact Part Selection
            ├─ Use forced part if provided, else weighted-random selection
            ├─ IWeaponContactSelector selects striking surface
            └─ Return selected EntityId
        
        [4.4] Damage Computation
            ├─ Call MiningDamageService.ComputeSwingDamage()
            ├─ Factor in:
            │   ├─ Weapon base damage stats
            │   ├─ Contact part (finishing vs structural)
            │   ├─ Wielder strength
            │   └─ Injury strength multiplier
            └─ Get rawDamage value
        
        [4.5] Effects Application
            ├─ Build EffectsContext (OnImpact trigger)
            ├─ Call IEffectsEngine.ApplyEffects()
            ├─ Collect damage modifiers
            ├─ Apply stamina/lifeforce deltas
            └─ Collect events generated
        
        [4.6] Weapon Impact Processing
            ├─ Call WeaponImpactPipeline.Apply()
            ├─ Apply stress to each part:
            │   ├─ Base stress from impact intensity
            │   ├─ Stress amplification from hardness (ore resistance)
            │   ├─ Check if stress >= breakage threshold
            │   ├─ Accumulate durability wear
            │   └─ Queue part for detachment if broken
            ├─ Process detached parts
            ├─ Track cascade instability events
            └─ Return updated weapon + wielder + events
        
        [4.7] Result Assembly
            └─ Return MiningSwingResult:
                ├─ Succeeded flag
                ├─ BlockReason (if failed)
                ├─ Updated weapon
                ├─ Updated wielder
                ├─ Detached part snapshots
                ├─ All events generated
                └─ Condition before/after
```

### Phase 5: Post-Swing Application (GraphicsEngine)

```
ExecuteOrchestratedSwing() returns → Back in MiningSwingHandler
    ↓
Update Character State
    ├─ Update character.StaminaCurrent from result
    ├─ Update character.LifeforceCurrent from result
    └─ Store updated weapon in character inventory
    ↓
Check Result Success
    ├─ If FAILED:
    │   └─ Show blocking reason (Weapon Broken, Can't Control, Too Exhausted)
    └─ If SUCCEEDED:
        ↓
        ApplyDigDamageToContacts()
            ├─ For each contacted tile:
            │   ├─ Resolve ore resistance for that tile
            │   ├─ Weight damage by hitCount distribution
            │   ├─ Call GameSessionController.TryDigVoxelAt() [underground]
            │   │   or .TryDigSurfaceTile() [surface]
            │   └─ Receive MineVoxelResult
            │
            └─ For each successful mine result:
                ├─ Create chunk yield via MiningYieldService
                ├─ Spawn dropped ResourceChunkEntity in world
                └─ Call HandleMineResult() for special outcomes
        ↓
        Show Feedback
        ├─ ShowFloatingText()
        │   ├─ Display effective damage
        │   ├─ Show ore type name
        │   └─ Color-code by outcome (hit/miss/resist/break)
        ├─ Play sound effect
        │   ├─ GameSoundId.PlayerSwing (swing)
        │   ├─ GameSoundId.WeaponHit (impact)
        │   └─ GameSoundId.WeaponMiss (no damage)
        └─ Render visual feedback
            ├─ Continue limb animation
            ├─ Apply weapon impact VFX
            ├─ Show floating damage numbers
            └─ Render dropped ore chunk
```

## Key Data Structures

### SwingContext (GraphicsEngine)

```csharp
struct SwingContext {
    bool HasWeapon                    // Whether weapon is equipped
    float Interval                    // Cooldown between swings
    double FallbackDamage             // Fallback if no weapon
    Character? Character              // Player character entity
    ItemInstance? Weapon              // Wielded weapon
    ICreatureStats? Wielder           // Character combat stats
    GripStyle GripStyle               // One-handed vs two-handed
    int ParticipatingHandCount        // Number of hands wielding
}
```

### MiningSwingRequest (CoreGameEngine)

```csharp
class MiningSwingRequest {
    ICreatureStats Wielder            // Character performing swing
    ItemInstance Weapon               // Weapon being swung
    DefinitionId MaterialId           // Target material type
    double TargetHardness             // Ore resistance value
    long Tick                         // Game tick timestamp
    double InjuryStrengthMultiplier   // Injury penalty factor
    EntityId? ForcedContactPartId     // Override contact part
}
```

### MiningSwingResult (CoreGameEngine)

```csharp
class MiningSwingResult {
    bool Succeeded                    // Was swing executed successfully?
    SwingBlockReason BlockReason      // Reason if blocked
    ItemInstance UpdatedWeapon        // Weapon after stress/damage
    ICreatureStats UpdatedWielder     // Character after stamina drain
    List<DetachedPartSnapshot> DetachedParts  // Parts broken off
    List<IGameEvent> Events           // All events generated
    double ConditionBefore/After      // Durability change
    double LifeforceDrained           // Lifeforce consumed
    bool WeaponBroken                 // Weapon destroyed?
}
```

### UndergroundMiningSwingSession (GraphicsEngine)

```csharp
class UndergroundMiningSwingSession {
    UndergroundMiningSwingPhase Phase // Striking or Recovering
    AttackId MiningAttackId           // Animation type
    float AttackSpeedScale            // Speed multiplier from injuries
    Character Character               // Player character
    ItemInstance Weapon               // Wielded weapon
    ICreatureStats Wielder            // Combat stats snapshot
    float Interval                    // Swing cooldown
    GripStyle GripStyle               // Grip configuration
    int ParticipatingHandCount        // Hand count
    bool DamageResolved               // Whether impact happened
}
```

## Critical Boundaries

### GraphicsEngine → CoreGameEngine

- **MiningSwingHandler** calls **IMiningSwingOrchestrator.ExecuteSwing()**
- **DungeonInteractionController** calls **GameSessionController.TryDigVoxelAt/TryDigSurfaceTile**
- Communication via immutable data structures (MiningSwingRequest, MiningSwingResult)
- CoreGameEngine has **no knowledge** of Nez, MonoGame, or rendering

### Separation of Concerns

| Layer | Responsibility | Example Classes |
|-------|-----------------|-----------------|
| **GraphicsEngine** | Input routing, contact detection (OBB), animation timing, visual/audio feedback | DungeonInteractionController, MiningSwingHandler, UndergroundMiningSwingSession |
| **CoreGameEngine** | Damage calculation, stamina cost, weapon stress, durability, event generation | MiningSwingOrchestrator, MiningDamageService, WeaponImpactPipeline, EffectsEngine |
| **DataAccess** | Definitions, balance tuning, material properties | IDefinitionStore, MaterialDefinition |

## Control Flow Summary

1. **Input** → DungeonInteractionController detects left-click
2. **Route** → Delegates to MiningSwingHandler.ProcessDigSwing()
3. **Prepare** → SwingContext built from player state
4. **Contact Detection** → OBB cast and tile impacts collected
5. **Core Execution** → ExecuteOrchestratedSwing() calls IMiningSwingOrchestrator
6. **Validation** → Preconditions checked (weapon, handling, stamina)
7. **Stamina** → Drain applied with penalties
8. **Damage** → Computed from weapon stats and wielder strength
9. **Effects** → OnImpact triggers modify damage
10. **Stress** → WeaponImpactPipeline applies to parts, checks breakage
11. **Yield** → MiningYieldService creates dropped ore chunks
12. **Feedback** → Floating text, sound, visual effects shown
13. **State** → World updated, chunks spawned, character modified

## File Locations

### GraphicsEngine

- [DungeonInteractionController.cs](../../RandomDungeonFighter.GraphicsEngine/Services/Contollers/DungeonInteractionController.cs)
- [MiningSwingHandler.cs](../../RandomDungeonFighter.GraphicsEngine/Services/Handlers/MiningSwingHandler.cs)
- [UndergroundMiningSwingSession.cs](../../RandomDungeonFighter.GraphicsEngine/Services/Mining/UndergroundMiningSwingSession.cs)
- [MiningSwingWallStop.cs](../../RandomDungeonFighter.GraphicsEngine/Services/Mining/MiningSwingWallStop.cs)

### CoreGameEngine

- [IMiningSwingOrchestrator.cs](../../RandomDungeonFighter.CoreGameEngine/Services/Mining/IMiningSwingOrchestrator.cs)
- [MiningSwingOrchestrator.cs](../../RandomDungeonFighter.CoreGameEngine/Services/Mining/MiningSwingOrchestrator.cs)
- [MiningDamageService.cs](../../RandomDungeonFighter.CoreGameEngine/Services/Mining/MiningDamageService.cs)
- [MiningYieldService.cs](../../RandomDungeonFighter.CoreGameEngine/Services/Mining/MiningYieldService.cs)

## Related Systems

- **Stamina System** — Cost calculation with drain zone multipliers
- **Weapon Impact Pipeline** — Part stress, durability, breakage
- **Effects Engine** — OnImpact effect application and damage modification
- **Character Service** — Player state updates, inventory management
- **Session Controller** — World state queries and voxel modification
- **Floating Text Manager** — Visual feedback presentation
- **Sound Service** — Audio feedback for swings, hits, misses

## Architecture Preservation Notes

This system exemplifies best practices for maintaining separation:

✅ **Core remains engine-agnostic**: MiningSwingOrchestrator knows nothing of Nez, MonoGame, or rendering  
✅ **Graphics layer handles presentation**: Input routing, OBB contact detection, animation timing  
✅ **Clear data contracts**: MiningSwingRequest/Result ensure loose coupling  
✅ **Dependency injection**: All services injected, enabling testing and substitution  
✅ **Event-based feedback**: Effects and events flow through immutable data structures  

This architecture will survive an engine change — Core logic can be consumed by any renderer via the IMiningSwingOrchestrator interface.
