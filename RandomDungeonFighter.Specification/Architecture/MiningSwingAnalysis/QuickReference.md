# Mining Swing - Quick Reference Guide

## Entry Points

### From DungeonInteractionController

```csharp
// Input arrives here - routes mining swings
bool ProcessMouseInteractions(MouseState mouse, MouseState prevMouse, bool popupOpen)
    ↓ if mining swing selected:
MiningSwingHandler.ProcessDigSwing(MouseState mouse, bool underground, (int, int)? hoverTile)
```

## Main Execution Paths

### Underground Mining (Per-Frame Integration)

```
ProcessDigSwing() [initial click]
├─ PrepareSwingContext()
├─ StartUndergroundMiningSwing()
│  └─ Creates UndergroundMiningSwingSession
│     └─ Activates limb animation
│
TickUndergroundMiningSwing() [each frame - called from scene update]
├─ Check limbRenderer.IsActionSwingActive
├─ SampleUndergroundWeaponContacts()
│  └─ CollectMiningContacts(..., underground: true, ...)
├─ On hit: ExecuteOrchestratedSwing()
└─ ApplyDigDamageToContacts()
```

### Surface Mining (Immediate Execution)

```
ProcessDigSwing() [single frame]
├─ PrepareSwingContext()
├─ CollectMiningContacts(..., underground: false, hoverTile)
├─ ExecuteOrchestratedSwing()
└─ ApplyDigDamageToContacts()
```

## Critical Methods

### MiningSwingHandler

| Method | Purpose | Input | Output |
|--------|---------|-------|--------|
| `ProcessDigSwing()` | Route mouse input, initiate swing | MouseState, mode, hover tile | void |
| `TickUndergroundMiningSwing()` | Per-frame OBB sampling for underground | deltaSeconds, limb renderer, scale | void |
| `PrepareSwingContext()` | Build swing metadata from character | underground mode | SwingContext |
| `CollectMiningContacts()` | Cast weapon OBB and collect impacts | swing context, target | MiningContactResolution |
| `ExecuteOrchestratedSwing()` | Orchestrate damage/stress in Core | context, tile, contact part | (effectiveDmg, resistance) |
| `ApplyDigDamageToContacts()` | Distribute damage to tiles and create yields | contacts, effective damage | void |

### MiningSwingOrchestrator

| Method | Purpose | Input | Output |
|--------|---------|-------|--------|
| `ExecuteSwing()` | Full swing pipeline: validate, drain stamina, damage, stress | MiningSwingRequest | MiningSwingResult |

## Service Dependencies

```
MiningSwingHandler requires:
├─ MiningYieldService → Create dropped ore chunks
├─ MiningDamageService → Compute damage values
├─ GripAssessmentService → Determine grip configuration
├─ IMiningSwingOrchestrator → Execute full swing logic
├─ CharacterService → Get/update character state
├─ GameSessionController → Query/modify world state
├─ IDefinitionStore → Look up definitions
├─ FloatingTextManager → Show damage feedback
└─ SoundService → Play audio

MiningSwingOrchestrator requires:
├─ MiningDamageService → Compute swing damage
├─ WeaponImpactPipeline → Apply weapon stress
├─ IStaminaService → Drain stamina
├─ IEffectsEngine → Apply OnImpact effects
├─ IWeaponContactSelector → Choose striking part
├─ IDerivedStatsService → Compute weapon/wielder stats
└─ IDefinitionStore → Look up definitions
```

## Data Flow - Simplified

```
Input: MouseState, underground flag, hover tile
   ↓
Weapon + Character lookup → SwingContext
   ↓
OBB vs World → MiningContactResolution
   ↓
ExecuteOrchestratedSwing()
   ├─ Validate preconditions
   ├─ Drain stamina
   ├─ Compute damage
   ├─ Apply effects
   ├─ Apply weapon stress
   └─ Return MiningSwingResult
   ↓
Distribute damage to tiles
   ↓
Create ore chunks via MiningYieldService
   ↓
Update world state
   ↓
Show feedback: floating text, sound, animation
```

## Mode Differences

### Underground Mining

- **Triggering**: Single frame when mouse pressed + dig cooldown elapsed
- **Contact Detection**: Per-frame OBB sampling during animation
- **When Damage Applied**: On first hit detected (interrupts animation)
- **Phase Tracking**: Striking → Recovering (no further processing)
- **Contact Source**: Weapon OBB computed from limb pose at animation time

### Surface Mining

- **Triggering**: Single frame, requires hover tile present
- **Contact Detection**: Single OBB cast at click time
- **When Damage Applied**: Immediate, same frame as click
- **Phase Tracking**: Single execution, no per-frame continuation
- **Contact Source**: Weapon OBB from player position/facing toward tile

## Integration Points with Scene

### Required Callbacks Registered

```csharp
// In scene bootstrap:
MiningHandler = new MiningSwingHandler(
    ...,
    onMiningLimbSwingVisual: (speed, attackId) => { ... },
    onMiningLimbSwingStarted: (attackId) => { ... },
    ...
);

// These are invoked by MiningSwingHandler:
_onMiningLimbSwingVisual?.Invoke(speedFactor, miningAttackId);
    → Handles animation playback at computed speed
    
_onMiningLimbSwingStarted?.Invoke(miningAttackId);
    → Signals start of limb animation
```

### Per-Frame Updates

```csharp
// In DungeonGameScene.Update():

// Each frame:
1. DungeonInteractionController.TickMiningCooldown()
   └─ Decrement no-weapon message cooldown
   
2. DungeonInteractionController.ProcessMouseInteractions()
   └─ Route mouse clicks to handlers
   
3. MiningSwingHandler.TickUndergroundMiningSwing()
   └─ Sample underground OBB contacts per frame
```

## Validation & Preconditions

### Before Swing Executes

✓ Weapon must not be Broken  
✓ Handling ratio (strength / handlingDemand) ≥ minimum threshold  
✓ Stamina sufficient after all penalties applied  

### Penalties Applied to Stamina Cost

```
Base cost = BaseStaminaCostPerSwing

Complexity penalty = 1.0 + ComplexityScore * ComplexityMultiplierScale
Handling penalty = 1.0 / max(MinHandlingCap, handlingRatio)
Encumbrance penalty = 1.0 + EncumbranceRatio * EncumbranceCostScale

Final cost = Base * Complexity * Handling * Encumbrance * DrainZoneMultiplier
```

## Ore Resistance Calculation

```csharp
resistance = OreResistanceScale 
           * voxelMassKg
           * structuralFactor
           * durabilityFactor

where:
  voxelMassKg = material.Density * VoxelVolumeCubicMetres
  structuralFactor = 0.25 + (material.StructuralStrength * 2.75)
  durabilityFactor = 0.25 + (material.Durability * 1.75)
  OreResistanceScale = 10.0 (constant)
```

## Swing Interval Calculation

```csharp
interval = BaseSwingInterval / AttackSpeedFactor

Clamped to [MinSwingInterval, MaxSwingInterval]
where:
  BaseSwingInterval = 1.1 seconds
  MinSwingInterval = 0.35 seconds
  MaxSwingInterval = 4.0 seconds
  AttackSpeedFactor derived from weapon and wielder speed stats
```

## Damage Computation Pipeline

```
1. Get base weapon damage from weapon stats
2. Factor in contact part (finishing → higher transfer)
3. Apply wielder strength multiplier
4. Apply injury strength multiplier
5. Apply blood strength multiplier
6. OnImpact effects modify damage
7. Apply ore resistance scaling
8. Result: effective damage applied to tiles
```

## Event Generation

**MiningSwingOrchestrator generates:**
- Stamina drain event
- Damage application event
- Durability wear event
- Part detachment events (if parts break)
- Instability cascade events (if applicable)
- Effect-specific events from effects engine

**All events collected in MiningSwingResult.Events**

## Error Handling

### Block Reasons (swing prevented)

```csharp
enum SwingBlockReason {
    None,
    WeaponBroken,           // weapon.LifecycleState == Broken
    HandlingTooLow,         // strength / handlingDemand < minimum
    InsufficientStamina,    // not enough stamina after penalties
}
```

### Contact Detection Failures

- No contacts found → Miss animation plays, no damage applied
- Hover tile out of bounds → Skip swing
- Mouse over HUD → Block click

## Performance Considerations

### Per-Frame Cost (Underground)

- OBB vs tile grid collision check
- Normalized animation time sampling
- Contact list generation
- Single hit detection → immediate resolution

### Per-Click Cost (Surface)

- Single OBB cast
- Immediate contact collection
- Single orchestration call
- Distributed damage to contact tiles

## Testing Points

1. **Precondition Validation** → Block swing with broken weapon, low handling, no stamina
2. **Stamina Drain** → Verify penalties applied correctly
3. **Damage Calculation** → Check ore resistance scaling
4. **Part Detachment** → Weapon stress causes breakage
5. **Tile Damage Distribution** → Multiple contacts share damage
6. **Ore Yield** → Purity/yield computed correctly
7. **Mode Switching** → Underground and surface both execute correctly
8. **Cooldown** → Door click prevents accidental swing
9. **Animation Interrupt** → Underground swing stops on hit
10. **Event Generation** → All events properly collected and returned
