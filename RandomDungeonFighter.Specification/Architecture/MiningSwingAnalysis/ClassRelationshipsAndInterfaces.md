# Mining Swing System - Class Relationships & Interfaces

## Class Hierarchy Map

### GraphicsEngine Layer

```
DungeonInteractionController
├─ Dependency: GameSessionController (Core)
├─ Dependency: Func<bool> isMouseOverHud
├─ Dependency: Func<Vector2> getCameraPx
├─ Dependency: Func<float> getTileSize
├─ Dependency: Func<(int,int)?> getHoverTile
├─ Dependency: Action<int> setSurfaceInfoDungeonIndex
├─ Dependency: Func<bool> isMiningSwingSelected
├─ Dependency: Action<bool,bool> tryBeginPlayerCombatSwing
└─ Dependency: Func<bool> hasPickupTargets
    ↓ delegates mining to:
    MiningSwingHandler
    ├─ Holds: UndergroundMiningSwingSession? (per-frame state)
    ├─ Dependency: MiningYieldService (Core)
    ├─ Dependency: MiningDamageService (Core)
    ├─ Dependency: GripAssessmentService (Graphics)
    ├─ Dependency: IMiningSwingOrchestrator (Core interface)
    ├─ Dependency: IDefinitionStore (Core)
    ├─ Dependency: CharacterService (Graphics)
    ├─ Dependency: GameSessionController (Core)
    ├─ Dependency: FloatingTextManager (Graphics)
    ├─ Dependency: SwingAnimState (Graphics state)
    ├─ Dependency: List<DroppedPart> (Graphics state)
    ├─ Dependency: SoundService (Graphics)
    └─ Dependency: Func<Character, ...> tryGetWeaponGripWorldTiles

UndergroundMiningSwingSession
├─ Property: UndergroundMiningSwingPhase Phase (enum)
├─ Property: AttackId MiningAttackId
├─ Property: float AttackSpeedScale
├─ Property: Character Character
├─ Property: ItemInstance Weapon
├─ Property: ICreatureStats Wielder
├─ Property: float Interval
├─ Property: GripStyle GripStyle
├─ Property: int ParticipatingHandCount
└─ Property: bool DamageResolved

MiningSwingWallStop
└─ Data class for stop factor computation

MiningRayTrace, MiningRaySample, MeleeWeaponPartHitbox
└─ Debug/tracing data structures
```

### CoreGameEngine Layer

```
IMiningSwingOrchestrator (Interface)
└─ MiningSwingResult ExecuteSwing(MiningSwingRequest request)
    ↓ implemented by:
    MiningSwingOrchestrator
    ├─ Dependency: IDefinitionStore
    ├─ Dependency: IDerivedStatsService
    ├─ Dependency: IStaminaService
    ├─ Dependency: IEffectsEngine
    ├─ Dependency: WeaponImpactPipeline
    ├─ Dependency: IWeaponContactSelector
    ├─ Dependency: MiningDamageService
    ├─ Dependency: EffectsContextBuilder
    └─ Dependency: CombatTuning

MiningDamageService
├─ Dependency: IDefinitionStore
├─ Dependency: IDerivedStatsService
└─ Methods:
    ├─ double ComputeOreResistance(DefinitionId materialId)
    ├─ double ComputeSwingDamage(ItemInstance weapon, ICreatureStats wielder, ...)
    ├─ double ComputeSwingInterval(ItemInstance weapon)
    └─ double GetOreHardness(DefinitionId materialId)

MiningYieldService
├─ Dependency: IDefinitionStore
└─ Method:
    └─ ResourceChunkEntity? CreateChunkYield(MineVoxelResult result)

WeaponImpactPipeline
├─ Processes weapon stress and durability
├─ Triggers part detachment
└─ Generates instability events

GameSessionController
├─ Queries world state
└─ Methods:
    ├─ MineVoxelResult TryDigVoxelAt(int x, int y, double damage, ...)
    ├─ MineVoxelResult TryDigSurfaceTile(int x, int y, double damage, ...)
    ├─ DefinitionId PeekMaterialAt(int x, int y, bool underground)
    ├─ double GetPlayerInjuryAttackSpeedMultiplier()
    └─ (int, int)? ResolveSurfaceEntryDungeonIndex(int x, int y)
```

## Data Structure Relationships

```
MiningSwingRequest (Graph Engine → Core)
├─ ICreatureStats Wielder
├─ ItemInstance Weapon
├─ DefinitionId MaterialId
├─ double TargetHardness
├─ long Tick
├─ double InjuryStrengthMultiplier
└─ EntityId? ForcedContactPartId

    ↓ processed by MiningSwingOrchestrator ↓

MiningSwingResult (Core → Graph Engine)
├─ bool Succeeded
├─ SwingBlockReason BlockReason
├─ ItemInstance UpdatedWeapon
├─ ICreatureStats UpdatedWielder
├─ List<DetachedPartSnapshot> DetachedParts
├─ List<IGameEvent> Events
├─ double ConditionBefore/After
├─ double LifeforceDrained
└─ bool WeaponBroken

    ↓ used by MiningSwingHandler ↓

MiningContactResolution
├─ List<MiningTileContact> Contacts
├─ EntityId? SelectedContactPartId
├─ float ImpactAlongFacingTiles
├─ float GripWorldX / GripWorldY
└─ [implicit] Contact distribution weights

    ↓ distributed to tiles ↓

MineVoxelResult (returned by GameSessionController)
├─ bool Success
├─ DefinitionId MaterialId
├─ ResourceChunkEntity? DroppedChunk
├─ double VolumeEmitted
└─ List<IGameEvent> Events

    ↓ converted by MiningYieldService ↓

ResourceChunkEntity
├─ Vector3 WorldPosition
├─ double MassKg
├─ DefinitionId MaterialId
├─ double Purity
├─ double YieldFactor
└─ PhysicalDimensions
```

## Interface Dependencies

```
ICreatureStats
├─ Properties: StaminaCurrent, LifeforceCurrent, Strength, BloodStrengthMultiplier
└─ Used by: MiningSwingOrchestrator, MiningDamageService

IDefinitionStore
├─ Methods: GetMaterial(id), GetLimits(), GetEquipment(id)
└─ Used by: MiningDamageService, MiningSwingOrchestrator, MiningYieldService

IDerivedStatsService
├─ Methods: ComputeItem(...), ComputeEncumbrance(...)
└─ Used by: MiningSwingOrchestrator, MiningDamageService

IStaminaService
├─ Methods: Drain(...), GetDrainMultiplier(...), GetZone(...)
└─ Used by: MiningSwingOrchestrator

IEffectsEngine
├─ Methods: ApplyEffects(context, defs)
└─ Used by: MiningSwingOrchestrator

IWeaponContactSelector
├─ Methods: Select(request, defs)
└─ Used by: MiningSwingOrchestrator

WeaponImpactPipeline
├─ Methods: Apply(request, defs, context)
└─ Used by: MiningSwingOrchestrator
```

## Method Call Chain

### Complete Swing Execution Path

```
1. DungeonInteractionController.ProcessMouseInteractions(mouse, prevMouse, popupOpen)
   └─ Validates: not over HUD, game mode matches
   
2. MiningSwingHandler.ProcessDigSwing(mouse, underground, hoverTile)
   └─ Validates: dig cooldown elapsed, swing selected
   
3. MiningSwingHandler.PrepareSwingContext(underground)
   ├─ Calls: CharacterService.GetPlayerCharacter()
   ├─ Calls: CharacterService.GetWieldedWeapon()
   ├─ Calls: GripAssessmentService.Assess(...)
   └─ Returns: SwingContext struct
   
4. Branch: Underground vs Surface
   
   4a. UNDERGROUND:
       ├─ MiningSwingHandler.StartUndergroundMiningSwing(ctx, attackId, scale)
       │  └─ Creates: UndergroundMiningSwingSession
       │
       └─ MiningSwingHandler.TickUndergroundMiningSwing() [per frame]
          ├─ Calls: SampleUndergroundWeaponContacts(...)
          ├─ Calls: CollectMiningContacts(..., underground: true)
          └─ On hit:
             └─ Goto step 5
   
   4b. SURFACE:
       └─ Calls: MiningSwingHandler.CollectMiningContacts(..., underground: false)
          ├─ Casts weapon OBB
          ├─ Returns: MiningContactResolution with hit tiles
          └─ Goto step 5
   
5. MiningSwingHandler.ExecuteOrchestratedSwing(ctx, tileX, tileY, ...)
   ├─ Calls: GameSessionController.PeekMaterialAt(tileX, tileY, underground)
   ├─ Calls: MiningDamageService.GetOreHardness(materialId)
   ├─ Creates: MiningSwingRequest
   │
   ├─ Calls: IMiningSwingOrchestrator.ExecuteSwing(request)
   │  │
   │  └─ MiningSwingOrchestrator.ExecuteSwing()
   │     ├─ [5.1] Validates preconditions
   │     ├─ [5.2] Calls: IStaminaService.Drain(...)
   │     ├─ [5.3] Calls: IWeaponContactSelector.Select(...)
   │     ├─ [5.4] Calls: MiningDamageService.ComputeSwingDamage(...)
   │     ├─ [5.5] Calls: IEffectsEngine.ApplyEffects(...)
   │     ├─ [5.6] Calls: WeaponImpactPipeline.Apply(...)
   │     └─ Returns: MiningSwingResult
   │
   ├─ Updates: character.StaminaCurrent from result
   ├─ Updates: character.LifeforceCurrent from result
   └─ Returns: (effectiveDmg, oreResistance) tuple
   
6. MiningSwingHandler.ApplyDigDamageToContacts(contacts, effectiveDmg, underground)
   ├─ For each contact:
   │  ├─ Calls: MiningDamageService.ComputeOreResistance(materialId)
   │  ├─ Distributes: effectiveDmg by contact.HitCount ratio
   │  ├─ Calls: GameSessionController.TryDigVoxelAt() OR .TryDigSurfaceTile()
   │  └─ Receives: MineVoxelResult
   │
   ├─ For each successful result:
   │  ├─ Calls: MiningYieldService.CreateChunkYield(result)
   │  └─ Spawns: ResourceChunkEntity in world
   │
   └─ Calls: HandleMineResult(result, impactX, impactY)
      ├─ Shows: ShowFloatingText(...)
      └─ Plays: SoundService.Play(...)

7. Feedback & Presentation
   ├─ Shows: Floating text (damage, ore type, outcome)
   ├─ Plays: Sound effects (swing, hit, miss)
   └─ Renders: Animation, VFX, dropped ore
```

## Dependency Injection Points

### MiningSwingHandler Constructor

```csharp
MiningSwingHandler(
    MiningYieldService? miningYield,
    MiningDamageService? combatDamage,
    GripAssessmentService? gripAssessment,
    IMiningSwingOrchestrator? combatOrchestrator,
    IDefinitionStore? definitionStore,
    CharacterService characterService,
    GameSessionController sessionController,
    FloatingTextManager floatingTextMgr,
    SwingAnimState swingAnim,
    List<DroppedPart> droppedParts,
    SoundService? soundService,
    Func<bool> isMouseOverHud,
    Action<float, AttackId>? onMiningLimbSwingVisual,
    Action invalidateWeaponCache,
    Func<Character, float, float, double, double, float, (bool, float, float)>? tryGetWeaponGripWorldTiles,
    Action<AttackId>? onMiningLimbSwingStarted
)
```

### MiningSwingOrchestrator Constructor

```csharp
MiningSwingOrchestrator(
    IDefinitionStore defs,
    IDerivedStatsService derived,
    IStaminaService stamina,
    IEffectsEngine effects,
    WeaponImpactPipeline weaponImpact,
    IWeaponContactSelector contactSelector,
    MiningDamageService combatDamage,
    EffectsContextBuilder effectsBuilder,
    CombatTuning? tuning = null
)
```

## Enum Definitions

```csharp
enum UndergroundMiningSwingPhase {
    Striking,      // Animation in progress, checking for hit
    Recovering,    // Hit occurred, damage resolved, waiting for animation end
}

enum SwingBlockReason {
    None,
    WeaponBroken,
    HandlingTooLow,
    InsufficientStamina,
}

enum GripStyle {
    OneHanded,
    TwoHanded,
    Dual,
}

enum AttackId {
    MiningAngled,    // Attack animation variant 1
    MiningOverhead,  // Attack animation variant 2
}
```

## Constants & Configuration

```csharp
// MiningSwingHandler
const float DoorClickDigCooldown = 0.25f;
float DigCooldown = 0.15f (default interval);

// MiningDamageService
const double OreResistanceScale = 10.0;
const double BaseSwingInterval = 1.1;
const double MinSwingInterval = 0.35;
const double MaxSwingInterval = 4.0;
const double MiningDamageScale = 0.00115; // CombatTuning default; ~0.5 kg/min starter pick on iron ore

// MiningYieldService
const double MinRawPurity = 0.3;
const double MaxRawPurity = 1.0;
const double MinYield = 0.01;
const double MaxYield = 1.0;
```

## Event Types Generated

```
From MiningSwingOrchestrator:
├─ StaminaDrainEvent
├─ DamageApplicationEvent
├─ DurabilityWearEvent
├─ PartDetachmentEvent (per detached part)
├─ WeaponInstabilityEvent
├─ CascadeInstabilityEvent
└─ EffectSpecificEvents (from OnImpact effects)

From GameSessionController (voxel dig):
├─ VoxelDugEvent
├─ OreDepositBrokenEvent
└─ MaterialDropEvent
```

## State Mutations

### Character (ICreatureStats)

- `StaminaCurrent` ← decreased by stamina drain
- `LifeforceCurrent` ← modified by effects or impact

### Weapon (ItemInstance)

- `LifecycleState` → may transition to Broken
- `Parts` → durability decreased, may be removed
- `Instability` → increased by stress
- `TotalConditionRatio` → decreased

### World State (via GameSessionController)

- Voxels → marked as mined
- Tiles → updated state
- Entities → ResourceChunkEntity spawned

### UI/Presentation (FloatingTextManager, SoundService)

- Floating text → displayed at impact
- Sound → played for swing, hit, or miss
