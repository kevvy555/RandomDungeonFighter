# Mining ↔ Item System Integration Plan

## Current State Audit

### What the Core Engine Already Has (Implemented)

| Component | File(s) | Status | Notes |
|---|---|---|---|
| **Derived Stats Service** | `DerivedStatsService.cs` | ✅ Implemented | Computes mass, CoM, inertia, complexity, handling demand, damage potential, attack speed factor, encumbrance. Uses `IMaterialAggregationService`. |
| **Structural Stress Service** | `StructuralStressService.cs` | ✅ Implemented | Full impact stress pipeline: selects contact part → computes stress → evaluates tolerance → triggers detachment if exceeded. Integrates magical reinforcement. |
| **Impact Resolver (Contact Selection)** | `RandomActiveContactResolver.cs` | ✅ Implemented | Deterministic contact selection from finishing parts using caller-provided roll. Heuristic filtering by part definition name (blade, edge, head, etc.). |
| **Detachment Service** | `DetachmentService.cs` | ⚠️ Stub | Removes parts but doesn't walk the downstream subgraph — only removes the named root part. Cascade not fully implemented. |
| **Effects Engine** | `EffectsEngine.cs` | ✅ Implemented | Full trigger/stacking/scaling pipeline for DamageModifier, Status, Structural, and Resource effect categories. Respects hard caps. |
| **Effects Context Builder** | `EffectsContextBuilder.cs` | ✅ Implemented | Bridges derived stats → EffectsContext with all scaling axes (edge mass, leverage, handling ratio, MQ, AQ, etc.). |
| **Magical Reinforcement** | `MagicalReinforcementService.cs` | ✅ Implemented | Reinforcement: increases tolerance, drains lifeforce proportional to deficit, respects conductivity/affinity. No partial reinforcement. |
| **Lifeforce Service** | `LifeforceService.cs` | ✅ Implemented | Drain and regeneration with bounds. |
| **Magic Collapse Service** | `MagicCollapseService.cs` | ✅ Implemented | Passive drain tick, collapse when lifeforce depleted on magic-dependent items. |
| **Magic Dependency Tracking** | `MagicDependencyService.cs` | ✅ Implemented | Marks/cleans magic-dependent joints on `ItemMagicState`. |
| **Item System Facade** | `ItemSystemFacade.cs` | ✅ Implemented | Thin orchestration: assembly, derived stats, impact, magic tick, effects, persistence. |
| **Validation Service** | `ValidationService.cs` | ✅ Exists | Single validation pipeline with `ValidationContext` / `ValidationScope`. |
| **Hard Limits Definition** | `HardLimitsDef.cs` + `DefaultHardLimits.cs` | ✅ Implemented | All spec §15 limits modelled: part caps, augment caps, magic caps, quality caps, effect caps, handling safety, cascade safety. |
| **Character Instance (Items)** | `CharacterInstance.cs` | ✅ Implemented | Strength, Dexterity, Intelligence, CraftingSkill, Lifeforce, CarryMass, Essence. |
| **Character (Gameplay)** | `Character.cs` | ✅ Implemented | Full gameplay model with `ToItemsCharacter()` bridge. Has Lifeforce, Essence, Encumbrance, Inventory, Equipment, MaterialBag. **No stamina fields.** |
| **Part Instance** | `PartInstance.cs` | ✅ Implemented | Has MQ, AQ, `DurabilityState` (Current01 0..1), `InstabilityState` (Current int). |
| **Material Definitions** | `MaterialDef.cs` | ✅ Implemented | Full BaseProps: Density, StructuralStrength, Durability, Flexibility, MagicalAffinity, MagicalConductivity, Stability, InherentEssence. Mining ranges for purity/yield. |
| **Mining Damage Service** | `MiningDamageService.cs` | ✅ Implemented | `ComputeSwingDamage` (uses DerivedStatsService), `ComputeSwingInterval`, `ComputeOreResistance`, `GetOreHardness`. |
| **Mining Yield Service** | `MiningYieldService.cs` | ✅ Implemented | Converts `MineVoxelResult` → `MaterialInstance` with deterministic purity/yield from spatial position. |
| **Material Aggregation** | `MaterialAggregationService.cs` | ✅ Exists | Computes effective material properties per part (density, strength, etc.). |
| **Combat Models** | `CombatModels.cs` | ✅ Defined | `AttackContext`, `AttackResult`, `DamageBreakdown`, `HostRandomness` — full PvP-ready. |
| **Combat Resolution Interface** | `ICombatResolutionService.cs` | ⬜ Interface only | `ResolveAttack(AttackContext, IDefinitionStore, IValidationService) → AttackResult` — **no implementation found**. |
| **Stress Solver Interface** | `IStressSolver.cs` | ⬜ Interface only | Higher-level stress solver for simulation pipeline — not implemented. |
| **Magic Flow Solver Interface** | `IMagicFlowSolver.cs` | ⬜ Interface only | `ApplyReinforcement(MagicFlowContext)` — not implemented. |
| **Instability Engine Interface** | `IInstabilityEngine.cs` | ⬜ Interface only | `Apply(InstabilityContext)` — not implemented. |
| **Detach Cascade Interface** | `IDetachCascadeService.cs` | ⬜ Interface only | Full cascade resolution — not implemented. |
| **Encumbrance** | In `DerivedStatsService` | ✅ Implemented | `ComputeEncumbrance` returns ratio, movement/stamina/lifeforce multipliers. |
| **Events System** | `GameEvent.cs`, `EventTypes.cs` | ✅ Implemented | `IGameEvent` base, used throughout stress/effects/magic services. |
| **Item Assembly** | `ItemAssemblyService.cs` | ✅ Implemented | Create/Attach/Detach/Finalize with validation. |
| **Crafting Stage 1** | `Stage1ProcessingService.cs` | ✅ Implemented | Material processing with quality calculator. |
| **Part Fabrication** | `IPartFabricationService.cs` | ⬜ Interface only | Stage 2 — not implemented. |

### What the Mining System Currently Uses

The `DungeonGameScene` (GraphicsEngine) mining pipeline calls only:
1. `MiningDamageService.ComputeSwingDamage(weapon, wielder)` → uses `DerivedStatsService` internally
2. `MiningDamageService.ComputeSwingInterval(weapon, wielder)` → uses `DerivedStatsService` internally
3. `MiningDamageService.ComputeOreResistance(materialId)` → flat HP from material properties
4. `GameSessionController.TryDigVoxelAt/TryDigSurfaceTile` → multi-hit HP tracking + voxel destruction
5. `MiningYieldService.CreateYield(result)` → material drop generation
6. `CharacterService.AddMaterialToCurrentCharacter(stack)` → inventory deposit

**None** of the following core services are invoked during mining:
- `IStructuralStressService` (weapon stress per swing)
- `IEffectsEngine` (weapon effects on mine hit)
- `ILifeforceService` (magic drain)
- `IMagicCollapseService` (passive drain tick)
- Encumbrance computation
- Durability degradation
- Stamina consumption
- Handling ratio enforcement

---

## Gap Summary: What's Missing

### Gap 1: No Stamina System
**Problem**: `Character` and `CharacterInstance` have no stamina fields. `CharacterItemState` defines a `StaminaState` record but it's not bridged to gameplay.
**Impact**: Cannot implement stamina cost per mining swing.
**Required**:
- Add `StaminaCurrent`, `StaminaMax`, `StaminaRegenPerSecond` to `Character` and `CharacterInstance`.
- Add stamina drain/regen logic (parallel to `LifeforceService`).
- Bridge in `Character.ToItemsCharacter()`.

### Gap 2: No Weapon Stress on Mining
**Problem**: `StructuralStressService.ApplyImpact` exists and works, but mining never calls it.
**Impact**: Mining never risks weapon breakage regardless of ore hardness or weapon fragility.
**Required**:
- After each mine swing, build an `ImpactRequest` using ore hardness from `MiningDamageService.GetOreHardness()` and call `IItemSystemFacade.ApplyImpact()`.
- Handle the `StressApplyResult` — if joint failed, notify the player and degrade the weapon.

### Gap 3: No Durability Degradation on Mining
**Problem**: `PartInstance.Durability` (Current01) exists on every part but is never decremented during mining.
**Impact**: Tools last forever.
**Required**:
- After each mine swing, reduce durability on the active contact part.
- Degradation rate should scale with ore hardness, complexity, instability, and handling ratio (per spec §7).
- When `Current01 ≤ 0`, mark the part broken (lifecycle transition).

### Gap 4: No Stamina Cost per Swing
**Problem**: Mining swings are free — no resource cost.
**Required**:
- Compute stamina cost from derived stats (mass, strike intensity, handling ratio, complexity) as per spec §7/§8.
- Deduct before the swing. If insufficient stamina, block the swing (similar to no-weapon guard).

### Gap 5: No Handling Ratio Enforcement
**Problem**: `DerivedStatsService` computes `HandlingDemand` and the mining service computes a strength multiplier, but there's no enforcement of `MinHandlingRatioToInitiateAttack` from hard limits.
**Impact**: A weak character can swing a massive weapon at full speed.
**Required**:
- In `MiningDamageService` (or a new orchestrator), check `strength / handlingDemand < MinHandlingRatioToInitiateAttack` → block swing.
- Handling ratio already modulates attack speed factor in `DerivedStatsService`, so interval scaling is partially working.

### Gap 6: No Effects Resolution on Mine Hits
**Problem**: `EffectsEngine` is fully implemented but mining never triggers it.
**Impact**: Weapon augments/effects (e.g., fire enchantment for faster mining, stamina reduction) are ignored.
**Required**:
- After computing base swing damage, build an `EffectsContext` via `EffectsContextBuilder` with `TriggerType.OnImpact` and call `IItemSystemFacade.ApplyEffects()`.
- Apply the `DamageModifierDelta` to the mining damage before hitting the voxel.
- Apply `StaminaDelta` and `LifeforceDelta` to character.

### Gap 7: No Magical Lifeforce Drain During Mining
**Problem**: Magic-dependent or magic-assisted tools should drain lifeforce on each swing and/or passively. Neither path is called.
**Required**:
- The stress service already integrates `MagicalReinforcementService` which drains lifeforce. Connecting Gap 2 (weapon stress) automatically enables this.
- Additionally, call `IItemSystemFacade.TickMagic()` periodically (e.g., per swing or per second) for passive drain on magic-dependent tools.

### Gap 8: No Instability Tracking During Mining
**Problem**: `IInstabilityEngine` is interface-only. Even if implemented, mining never calls it.
**Required**:
- Implement `IInstabilityEngine` (applies instability delta to item's `MagicState.InstabilityLevel`, checks collapse threshold).
- After each mine swing with magic amplification or high complexity, invoke it.

### Gap 9: No MQ/AQ Quality Influence on Mining Performance
**Problem**: `MiningDamageService.ComputeSwingDamage` calls `DerivedStatsService` which computes damage potential, but `DerivedStatsService` doesn't currently factor MQ/AQ into damage potential, tolerance, or handling demand (it notes these as "placeholder/future").
**Required**:
- Enhance `DerivedStatsService.ComputeItem()` to apply MQ/AQ modifiers to damage potential, handling demand, and tolerance (within the hard caps from `HardLimitsDef`).

### Gap 10: No Encumbrance Effect on Mining
**Problem**: `ComputeEncumbrance` exists and returns multipliers, but nothing in the mining flow reads them.
**Required**:
- Compute encumbrance before mining tick. Apply `StaminaRegenMultiplier` and use encumbrance ratio to scale swing stamina cost.
- Optionally modulate swing interval via `MovementSpeedMultiplier`.

### Gap 11: No Tool Capability Category Check
**Problem**: The spec defines a "Tool Capability" category derived from composition. Currently, mining only checks if `MainHand != null`.
**Required**:
- This is a lower-priority, spec-forward feature. For now, any equipped weapon can mine (current behaviour). A future capability derivation engine would gate this.

### Gap 12: Detachment Cascade Incomplete
**Problem**: `DetachmentService` is a stub that only removes the named part, not the full downstream subgraph. `IDetachCascadeService` is interface-only.
**Required**:
- Implement full downstream subgraph walk in `DetachmentService`.
- Implement `IDetachCascadeService` to repeatedly evaluate stress after each detach (bounded by `MaxDetachCascadeIterations`).

### Gap 13: `ICombatResolutionService` Not Implemented
**Problem**: The full 12-step attack resolution pipeline (spec §10) has no implementation. This is the orchestrator that calls stress → magic → effects → instability → cascade in sequence.
**Required**:
- Implement `CombatResolutionService` that orchestrates the full attack/mine-swing resolution.
- Both mining and Branch 3 (attack) should use this single pipeline.

### Gap 14: Branch 3 Attack Uses Flat BaseDamage
**Problem**: The non-mining attack (line 393-411 in `DungeonGameScene`) uses `character.BaseDamage` instead of the item system.
**Required**:
- Route through the same combat resolution pipeline once `ICombatResolutionService` is implemented.

---

## Suggested Implementation Plan

### Phase 1: Core Plumbing (Foundation)
> These changes unblock everything else.

**1.1 Add Stamina to Character Model**
- Add `StaminaCurrent`, `StaminaMax`, `StaminaRegenPerSecond` fields to `Character.cs`.
- Add same fields to `CharacterInstance.cs`.
- Bridge in `Character.ToItemsCharacter()` and `Character.UpdateFromItemsCharacter()`.
- Create `IStaminaService` + `StaminaService` (parallel to `LifeforceService`): `Drain()`, `Regenerate()`.

**1.2 Implement IInstabilityEngine**
- Create `InstabilityEngine.cs` implementing `IInstabilityEngine`.
- Accumulates instability on `ItemMagicState.InstabilityLevel`.
- Checks against `HardLimitsDef.InstabilityCollapseThreshold` → triggers collapse event.
- Emits `IGameEvent` for instability changes.

**1.3 Complete DetachmentService (Downstream Walk)**
- Enhance `DetachmentService.DetachParts()` to BFS/DFS from each root, collecting all downstream parts via connections.
- Remove all downstream parts and their connections.

**1.4 Implement IDetachCascadeService**
- Create `DetachCascadeService.cs`.
- Loop: after each detach, recompute stress on remaining joints → if any exceed tolerance, detach again.
- Bounded by `MaxDetachCascadeIterations`.

### Phase 2: Combat Resolution Pipeline
> The single orchestrator that both mining and combat share.

**2.1 Implement CombatResolutionService**
- Implement `ICombatResolutionService` following the 12-step spec order:
  1. Select active contact point (via `IImpactResolver`)
  2. Compute physical damage (via `IDerivedStatsService`)
  3. Apply strike intensity
  4. Apply magical amplification (placeholder — magic flow solver)
  5. Apply damage modifiers (via `IEffectsEngine` with `TriggerType.OnImpact`)
  6. Apply status effects (via `IEffectsEngine`)
  7. Apply resource effects (via `IEffectsEngine`)
  8. Apply impact stress (via `IStructuralStressService`)
  9. Apply reinforcement (already integrated in stress service)
  10. Apply instability change (via `IInstabilityEngine`)
  11. Check structural failure + cascade (via `IDetachCascadeService`)
  12. Build and return `AttackResult` with all events and deltas.
- This service replaces ad-hoc damage computation in both mining and attack.

**2.2 Implement IStressSolver (Optional Higher-Level Wrapper)**
- May be folded into `CombatResolutionService` directly rather than a separate service.

**2.3 Implement IMagicFlowSolver (Stub/Minimal)**
- Minimal implementation: compute amplification magnitude from active amplifier nodes.
- Can remain a stub that returns 0 amplification until full magic flow topology is needed.

### Phase 3: Mining Service Enhancement
> Wire the new pipeline into the existing mining flow.

**3.1 Create MiningSwingOrchestrator**
- New service in `CoreGameEngine\Services\` that encapsulates the full per-swing logic:
  1. Check handling ratio ≥ `MinHandlingRatioToInitiateAttack` → reject if too low.
  2. Compute stamina cost → drain via `IStaminaService` → reject if insufficient.
  3. Compute swing damage via `MiningDamageService.ComputeSwingDamage()`.
  4. Build `EffectsContext` via `EffectsContextBuilder` → apply effects → modify damage.
  5. Compute ore resistance via `MiningDamageService.ComputeOreResistance()`.
  6. Apply weapon impact stress via `IStructuralStressService.ApplyImpact()` using `MiningDamageService.GetOreHardness()` as target hardness.
  7. Apply instability delta via `IInstabilityEngine`.
  8. Apply durability degradation to the active contact part.
  9. If magic-dependent: check lifeforce drain (already handled by stress service reinforcement path).
  10. Return a `MiningSwingResult` containing: effective damage, stamina cost, lifeforce drained, weapon events, weapon broken flag.

**3.2 Add Durability Degradation Helper**
- Create a helper method (in `MiningSwingOrchestrator` or a separate `DurabilityService`):
  - `DegradePart(PartInstance part, double severity, ItemDerivedStats derived, HardLimitsDef limits)`
  - Severity scales with ore hardness, complexity, instability, handling ratio.
  - Reduces `part.Durability.Current01`.
  - When ≤ 0: emits a `PART_BROKEN` event, marks item lifecycle as `Broken` if the contact part is critical.

**3.3 Integrate MQ/AQ into DerivedStatsService**
- Enhance `ComputeItem()`:
  - Apply MQ modifier to effective structural strength (capped by `MaxStrengthMultiplierFromMQ`).
  - Apply AQ modifier to handling demand reduction (capped by `MaxHandlingDemandReductionFromAQ`).
  - Apply AQ edge precision bonus to damage potential (capped by `MaxEdgePrecisionBonusFromAQ`).
  - Use diminishing returns curves as spec requires.

**3.4 Wire Encumbrance into Mining**
- Before mining tick, compute `EncumbranceDerived` for the character.
- Use `StaminaRegenMultiplier` to modulate stamina regen.
- Use encumbrance ratio as an additional stamina cost scaling factor on swings.

### Phase 4: GraphicsEngine Integration
> Connect the new orchestrator to the existing scene code.

**4.1 Expose MiningSwingOrchestrator to DungeonGameScene**
- Add the orchestrator to the service wiring that `DungeonGameScene` already uses (alongside `MiningDamageService`).
- Replace the current `ResolveMiningSwing()` → `TryDigVoxelAt()` → `HandleMineResult()` flow with:
  1. Call `MiningSwingOrchestrator.ExecuteSwing(...)` → get `MiningSwingResult`.
  2. If swing blocked (stamina, handling, broken weapon): show appropriate floating text.
  3. If swing succeeded: pass effective damage to `TryDigVoxelAt/TryDigSurfaceTile`.
  4. Handle weapon events (durability warning, part detached, weapon broken).
  5. Update character stamina/lifeforce from result.
  6. Call existing `HandleMineResult()` for voxel HP display + material deposit.

**4.2 Update Branch 3 (Non-Mining Attack) to Use Combat Resolution**
- Replace the flat `BaseDamage` path (line 393-411) with `ICombatResolutionService.ResolveAttack()`.
- Build `AttackContext` from character + equipped weapon + tile target.
- This unifies all weapon usage through the same pipeline.

**4.3 Add Stamina HUD Element**
- Display current/max stamina alongside existing HUD.
- Show floating text when swing is blocked due to insufficient stamina.
- Show warning when stamina is low.

**4.4 Add Weapon Durability HUD Indicator**
- Show durability bar/percentage for equipped weapon.
- Flash warning when durability is critically low.
- Show "Weapon Broken!" floating text on breakage.

### Phase 5: Polish & Tuning
> Calibrate numbers and edge cases.

**5.1 Tune Stamina Economy**
- Set base stamina costs, regen rates, and encumbrance scaling so mining feels right.
- Ensure light tools allow sustained mining; heavy tools require rest breaks.

**5.2 Tune Durability Economy**
- Set degradation rates so tools wear out meaningfully but not frustratingly.
- Low-quality tools break fast; high-quality tools last proportionally longer.

**5.3 Tune Stress/Breakage Thresholds**
- Ensure only extreme material/weapon mismatches cause breakage during mining.
- Mining soft materials should never stress a weapon; mining diamond with a wooden tool should break it fast.

**5.4 Add Mining-Specific Feedback Events**
- Emit events for: stamina depleted, durability low, weapon broken, magic exhausted.
- GraphicsEngine can render these as floating text, sounds, screen shake, etc.

---

## Dependency Order

```
Phase 1.1 (Stamina) ──────────────┐
Phase 1.2 (Instability Engine) ───┤
Phase 1.3 (Detachment Fix) ───────┼──→ Phase 2.1 (Combat Resolution) ──→ Phase 3.1 (Mining Orchestrator) ──→ Phase 4.1 (Scene Integration)
Phase 1.4 (Cascade Service) ──────┘                                       Phase 3.2 (Durability Helper)        Phase 4.2 (Attack Integration)
                                                                           Phase 3.3 (MQ/AQ in Derived)         Phase 4.3 (Stamina HUD)
                                                                           Phase 3.4 (Encumbrance Wire)          Phase 4.4 (Durability HUD)
                                                                                                                        ↓
                                                                                                                  Phase 5 (Tuning)
```

## Estimated Scope

| Phase | New Files | Modified Files | Estimated Size |
|---|---|---|---|
| Phase 1 | 3-4 new services | 3-4 existing models | Medium |
| Phase 2 | 1-2 new services | 0-1 facades | Medium-Large |
| Phase 3 | 1-2 new services | 2-3 existing services | Medium |
| Phase 4 | 0 new | 2-3 scene/HUD files | Medium |
| Phase 5 | 0 new | Config/constants tuning | Small |

## Files Likely Affected

### New Files
- `CoreGameEngine\Services\IStaminaService.cs`
- `CoreGameEngine\Services\StaminaService.cs`
- `CoreGameEngine\Items\Simulation\InstabilityEngine.cs`
- `CoreGameEngine\Items\Simulation\DetachCascadeService.cs`
- `CoreGameEngine\Items\Simulation\CombatResolutionService.cs`
- `CoreGameEngine\Services\MiningSwingOrchestrator.cs`
- `CoreGameEngine\Services\MiningSwingModels.cs`
- `CoreGameEngine\Services\DurabilityHelper.cs`

### Modified Files
- `CoreGameEngine\Models\Character.cs` (add stamina fields)
- `CoreGameEngine\Items\Instances\CharacterInstance.cs` (add stamina fields)
- `CoreGameEngine\Items\Derived\DerivedStatsService.cs` (MQ/AQ integration)
- `CoreGameEngine\Items\Combat\DetachmentService.cs` (downstream walk)
- `CoreGameEngine\Items\Facade\IItemSystemFacade.cs` (add mining/stamina methods)
- `CoreGameEngine\Items\Facade\ItemSystemFacade.cs` (wire new services)
- `GraphicsEngine\Scenes\DungeonGameScene.cs` (wire orchestrator, HUD)
