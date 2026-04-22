# Item Attributes Overview

> Source: `RandomDungeonFighter.CoreGameEngine\Items\`  
> Branch: `ImplementCrafting`

---

## Non-Derived Attributes

These are stored directly on the instance. Set at craft/load time and mutated by runtime systems.

### `ItemInstance` — Top Level

| Attribute | Type | Notes |
|---|---|---|
| `ItemId` | `EntityId` | Immutable identity |
| `RootPartId` | `EntityId` | Which part is the structural root |
| `Name` | `string` | Player-assigned name |
| `Parts` | `Dictionary<EntityId, PartInstance>` | All attached parts |
| `Connections` | `List<ConnectionInstance>` | All snap connections (parent→child, anchor slot, kind) |
| `Tags` | `HashSet<string>` | Arbitrary freeform flags |
| `OwnerCharacterId` | `EntityId?` | Who owns it |
| `LifecycleState` | `enum` | `Draft / Finalized / Invalid / Broken` |

### `ItemStressState` — `ItemInstance.StressState`

| Attribute | Type | Notes |
|---|---|---|
| `CurrentStress` | `double` | Total accumulated structural stress |
| `MaxTolerance` | `double` | Breaking threshold |
| `ConnectionStress` | `Dictionary<string, double>` | Per-connection stress values |
| `IsOverstressed` | `bool` *(computed)* | `CurrentStress > MaxTolerance` |

### `ItemMagicState` — `ItemInstance.MagicState`

| Attribute | Type | Notes |
|---|---|---|
| `CurrentEnergy` | `double` | Current lifeforce/magic charge |
| `MaxEnergy` | `double` | Cap |
| `InstabilityLevel` | `double` | 0.0–1.0 |
| `MagicDependentJoints` | `HashSet<string>` | Joint IDs requiring magic to stay coherent |
| `IsMagicDependent` | `bool` | Whether item needs magic to hold together |
| `PassiveDrainPerMinuteEstimate` | `double` | Stored estimate (not live-computed) |
| `IsCollapsed` | `bool` *(computed)* | `InstabilityLevel >= 1.0` |
| `IsEnergyDepleted` | `bool` *(computed)* | `CurrentEnergy <= 0.0` |

### `PartInstance` — Per Part

| Attribute | Type | Notes |
|---|---|---|
| `PartId` | `EntityId` | Unique instance identity |
| `DefinitionId` | `DefinitionId` | Links to `PartDef` (shape, category, anchors, effects) |
| `MaterialId` | `DefinitionId` | Links to `MaterialDef` |
| `MQ` | `int` | Material Quality — affects strength, durability, conductivity, density |
| `AQ` | `int` | Assembly Quality — affects flexibility, affinity, reinforcement |
| `Transform` | `Transform2D` | `(X, Y, RotationDeg, ScaleX, ScaleY)` — position on canvas |
| `Durability` | `DurabilityState` | `Current01` — 0.0 to 1.0 |
| `Instability` | `InstabilityState` | `Current` — 0 to max |

---

## Derived Attributes

These are **never stored** — recalculated on demand by calling service methods. Four layers exist.

### Layer 1 — Material Aggregation → `EffectiveMaterialProps`

**Method:** `MaterialAggregationService.AggregateForPart(part, additionalMaterials, defs)`  
**File:** `Items\Materials\MaterialAggregationService.cs`

Takes a part's `MaterialId + MQ + AQ` and outputs effective material properties.  
Quality is applied via a diminishing returns √ curve, capped by `HardLimitsDef`.

| Derived Property | Driven By |
|---|---|
| `Density` | Base density × MQ density-reduction factor |
| `StructuralStrength` | Base × MQ strength multiplier |
| `Durability` | Base × MQ durability multiplier |
| `Flexibility` | Base × AQ flex multiplier |
| `MagicalAffinity` | Base × AQ affinity multiplier |
| `MagicalConductivity` | Base × MQ conductivity multiplier |
| `Stability` | Intrinsic — unaffected by MQ/AQ |
| `InherentEssence` | Intrinsic — unaffected by MQ/AQ |

### Layer 2 — Item-Level Stats → `ItemDerivedStats`

**Method:** `DerivedStatsService.ComputeItem(item, wielder, defs)`  
**File:** `Items\Derived\DerivedStatsService.cs`  
**Interface:** `IDerivedStatsService`  
**Models:** `Items\Derived\DerivedModels.cs`

Aggregates all parts into item-level physics and combat stats.

| Derived Stat | How It's Calculated |
|---|---|
| `TotalMass` | Σ (`Density × ScaleX × ScaleY`) per part, capped by `MaxItemMass` |
| `CenterOfMassX` | Mass-weighted average of part X positions |
| `CenterOfMassY` | Mass-weighted average of part Y positions |
| `RotationalInertia` | Σ (`mass × distance²` from COM) |
| `ComplexityScore` | `Parts.Count + Connections.Count + (cycles × 5)`, capped at 10,000 |
| `HandlingDemand` | `TotalMass × maxRadius × (1 + complexity / 100)` |
| `DamagePotential` | `edgeMass + (TotalMass × leverage)` — edge parts inferred by definition id tokens |
| `AttackSpeedFactor` | `wielder.Strength / HandlingDemand` smoothed into 0.05–2.5 range |
| `IsMagicDependent` | Placeholder — `false` until magic engine is wired |
| `EstimatedLifeforceDrainPerHit` | Placeholder — `0.0` |
| `EstimatedPassiveDrainPerMinute` | Placeholder — `0.0` |
| `InstabilityRiskIndicator` | `(complexity / 10) + (TotalMass / 5)`, capped at `InstabilityMax` |

> **Edge mass heuristic:** Parts whose `DefinitionId` contains any of the tokens  
> `blade`, `edge`, `head`, `spike`, `axe`, `hammer`, `mace` are treated as contact/edge parts.  
> If none match, 35% of total mass is used as a conservative default.

### Layer 3 — Effects Context → `EffectsContext`

**Method:** `EffectsContextBuilder.Build(...)` → consumed by `EffectsEngine.ApplyEffects(...)`  
**File:** `Items\Simulation\EffectsContextBuilder.cs`

Feeds `ItemDerivedStats` into per-hit combat effect scaling.  
The `ScalingInput` enum (defined in `EffectDef.cs`) lists every axis an effect can scale from:

| Scaling Axis | Source |
|---|---|
| `EdgeMass` | `DamagePotential × 0.35` |
| `Leverage` | `√RotationalInertia / TotalMass` |
| `StrikeIntensity` | Caller-provided (0.0–1.0) |
| `AmplificationMagnitude` | Caller-provided |
| `InstabilityLevel` | `InstabilityRiskIndicator` (proxy) |
| `HandlingRatio` | `wielder.Strength / HandlingDemand` |
| `ComplexityScore` | From `ItemDerivedStats` |
| `MaterialQuality` | Max `MQ` across all parts (proxy) |
| `AssemblyQuality` | Max `AQ` across all parts (proxy) |

### Layer 4 — Character Encumbrance → `EncumbranceDerived`

**Method:** `DerivedStatsService.ComputeEncumbrance(character, items, defs)`  
**File:** `Items\Derived\DerivedStatsService.cs`

| Derived Stat | Formula |
|---|---|
| `TotalCarriedMass` | Sum of all item `TotalMass` values |
| `CarryCapacity` | `character.MaxCarryMass` |
| `EncumbranceRatio` | `TotalCarriedMass / CarryCapacity` |
| `MovementSpeedMultiplier` | `1 / (1 + ratio²)` clamped 0.05–1.0 |
| `StaminaRegenMultiplier` | `1 / (1 + ratio)` clamped 0.10–1.0 |
| `LifeforceRegenMultiplier` | `1 / (1 + ratio × 0.75)` clamped 0.25–1.0 |

---

## Reading All Attributes on an Item

Call the following in sequence to get a complete picture:

```csharp
// 1. Raw stored state — inspect the instance directly
ItemInstance item = ...;
// item.Name, item.LifecycleState, item.Tags
// item.StressState.CurrentStress, item.MagicState.CurrentEnergy, etc.
// item.Parts[id].MQ, .AQ, .Transform, .Durability, .Instability

// 2. Per-part effective material properties (MQ/AQ applied)
var agg = materialAggregationService.AggregateForPart(part, null, defs);
// → agg.Effective.Density, .StructuralStrength, .Durability, .Flexibility,
//   .MagicalAffinity, .MagicalConductivity, .Stability, .InherentEssence

// 3. Full item-level derived stats
var derived = derivedStatsService.ComputeItem(item, wielder, defs);
// → derived.TotalMass, .CenterOfMassX/Y, .RotationalInertia,
//   .ComplexityScore, .HandlingDemand, .DamagePotential,
//   .AttackSpeedFactor, .InstabilityRiskIndicator, etc.
```

---

## Attribute Source Map

```
ItemInstance
├── ItemId, RootPartId, Name, Tags, OwnerCharacterId, LifecycleState
├── StressState         → CurrentStress, MaxTolerance, ConnectionStress
├── MagicState          → CurrentEnergy, MaxEnergy, InstabilityLevel, PassiveDrainPerMinuteEstimate
└── Parts[]
    └── PartInstance
        ├── PartId, DefinitionId, MaterialId, MQ, AQ
        ├── Transform   → X, Y, RotationDeg, ScaleX, ScaleY
        ├── Durability  → Current01
        └── Instability → Current

─── Derived (on demand) ───────────────────────────────────────────────
MaterialAggregationService.AggregateForPart()
└── EffectiveMaterialProps
    → Density, StructuralStrength, Durability, Flexibility,
      MagicalAffinity, MagicalConductivity, Stability, InherentEssence

DerivedStatsService.ComputeItem()
└── ItemDerivedStats
    → TotalMass, CenterOfMassX/Y, RotationalInertia, ComplexityScore,
      HandlingDemand, DamagePotential, AttackSpeedFactor,
      IsMagicDependent, EstimatedLifeforceDrainPerHit,
      EstimatedPassiveDrainPerMinute, InstabilityRiskIndicator

DerivedStatsService.ComputeEncumbrance()
└── EncumbranceDerived
    → TotalCarriedMass, CarryCapacity, EncumbranceRatio,
      MovementSpeedMultiplier, StaminaRegenMultiplier, LifeforceRegenMultiplier
```
