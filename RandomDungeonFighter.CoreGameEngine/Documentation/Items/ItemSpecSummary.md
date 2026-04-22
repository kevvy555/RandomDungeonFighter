# Item Specification Summary

> Auto-generated summary of `ItemSpec_spec_manager_import.json`

---

## 1. Purpose & Design Principles
- Dynamic item crafting with meaningful **trade-offs** (no strictly "best" items).
- Items are **procedurally constructed** from parts + materials + dimensions.
- Final stats are **derived from rules**, never hardcoded per item.
- System supports **infinite variation** within constraints.
- Fully **extensible** — new item types, parts, materials, and effects require no redesign.

---

## 2. Supported Item Categories (Emergent)
Categories are **behavioural profiles derived from composition**, not preselected templates.

| Category | Triggered When | Enables |
|---|---|---|
| **Melee** | Offensive finishing part connected to structural core | Close-range attack, swing speed from weight/balance, multi-head attacks |
| **Ranged** | Propulsion-capable configuration exists | Projectile spawning, range calculation, draw/reload mechanics |
| **Wearable** | Designated for body slot, fits slot constraints | Passive stat modification, defensive resolution |
| **Deployable** | Supports placement, has world-instantiable form | World placement, independent update cycle, trap/AI logic |
| **Magical Artifact** | Contains magical components or energy interaction | Lifeforce drain, energy storage, effect amplification, instability |
| **Consumable** | One-time activation or depletion-on-use flag | Instant effect, item destruction or charge depletion |
| **Tool** | Environmental interaction function | Harvesting, crafting modification, environmental manipulation |

### Key Rules
- Categories are **automatically derived** from part composition.
- Multiple categories can **stack simultaneously**.
- Category-specific resource consumption (stamina, lifeforce, durability).
- Items support universal states: Held, Equipped, Placed, Activated, Damaged, Destroyed.

---

## 3. Part-Based Construction
All craftable items are built from **modular parts**. Behaviour emerges from composition.

### Part Categories
| Type | Role | Examples |
|---|---|---|
| **Structural** | Core framework, provides Major Anchors | Pole, handle, frame, core shaft |
| **Finishing** | Functional characteristics (damage, guard, propulsion) | Blade, bow limb, guard plate, crystal head |
| **Augment** | Modifies host part properties via Augment Anchors | Gem, spike, rune insert |

### Anchor System
- **Major Anchors**: Core structural attachment (Structural↔Structural, Structural↔Finishing). Support 1-to-many finishing attachments.
- **Augment Anchors**: Embedding only. Cannot participate in major links. Nested augmentation allowed.
- Anchors support extensible metadata: capacity, compatibility, size class, orientation, material/energy compatibility.

### Structural Rules
1. At least one Structural Part per item.
2. All non-augment parts form a single connected structure via Major Anchors.
3. Finishing parts must connect to at least one Structural part.
4. Augments embed via Augment Anchors only.
5. Dynamic structural integrity validation.

### Spatial Model
- Parts exist in 2D/3D coordinate space with position, scale, and rotation.
- Anchors update dynamically on transform changes.
- Proximity snapping + manual anchor selection.

---

## 4. Materials & Material Properties
Every part has **exactly one material**. Any part can use any material. No predefined restrictions.

### Core Properties
| Property | Influences |
|---|---|
| **Density** | Total weight, structural stress, handling demand, stamina cost, rotational inertia |
| **Structural Strength** | Anchor/link tolerance, resistance to detachment, weakest-link evaluation |
| **Durability** | Wear rate, failure under repeated stress, maintenance frequency |
| **Flexibility/Rigidity** | Shock absorption, tension viability, vibration propagation |
| **Magical Affinity** | Energy holding, effect amplification, instability growth |
| **Magical Conductivity** | Energy transmission efficiency, reinforcement coverage, path attenuation |

### Derived Item-Level Effects
- **Total Mass**: Sum of all part mass.
- **Weight Distribution**: Impacts rotational inertia, handling, leverage stress.
- **Weakest-Link Rule**: Survival constrained by lowest Strength in the critical subgraph.
- **Mixed-Material Interaction**: Affects load propagation, energy attenuation, reinforcement efficiency.

---

## 5. Structural Stress & Failure Model
Stress is derived from topology, mass distribution, and usage. Failure is **deterministic and immediate**.

### Stress Components
1. **Static Load Stress** — downstream branch mass relative to root.
2. **Lever/Distance Stress** — distance of downstream CoM from root (non-linear).
3. **Attachment Density Stress** — multiple finishing parts on one anchor share tolerance.
4. **Impact Stress** — event-based (melee strikes, ranged release, collisions), propagates back to root.

### Tolerance Model
- Derived from material strength, part size/geometry, anchor type modifier.
- **Weakest-Side Rule**: link tolerance constrained by weaker side.

### Failure Behaviour
- **Immediate** when Stress > Tolerance (no probabilistic failure, no degradation stage).
- Downstream subgraph detaches, preserving internal topology.
- Parent recalculates stress → possible **cascade** in same tick.
- Detached branches may be reattached.

### Magic Integration
- Physical evaluation first. If deficit exists, magic increases tolerance (never reduces stress).
- Items classified: **Physically Stable**, **Magic-Assisted**, **Magic-Dependent**.
- Magic-Dependent items collapse if energy reaches zero.

---

## 6. Magical Energy Flow Model
Energy flows through the Major Anchor graph. Node-Based Directed Flow with Attenuation.

### Node Types
| Type | Role |
|---|---|
| **Source** | Provides energy (crystals, character lifeforce) |
| **Conduit** | Transmits energy (defined by material conductivity) |
| **Amplifier** | Increases magnitude but increases instability/drain |
| **Sink (Effect)** | Consumes energy for damage, reinforcement, or projection |

### Key Rules
- Valid conductive path required from Source → Sink. No path = no effect.
- Energy attenuates based on conductivity and path length.
- Instability accumulates from high throughput, amplifier stacking, conductivity mismatches.
- Instability exceeding threshold → magical collapse → all reinforcement removed → structural cascade possible.

---

## 7. Derived Property Engine
Converts structural, material, magical, and handling state into **gameplay statistics**.

### Damage Model
- **Active Contact Selection**: Randomly select one eligible Finishing Part per attack.
- **Base Damage** = Edge Mass + Leverage (distance from root to contact).
- **Strike Intensity**: Continuous multiplier on damage, stress, stamina cost.
- **Magical Damage**: Added from amplification; removed instantly on energy collapse.

### Other Derived Stats
| Stat | Derived From |
|---|---|
| **Attack Speed** | Total mass, rotational inertia, handling efficiency, complexity |
| **Handling** | CoM offset, rotational inertia, stability, complexity, instability |
| **Stamina Cost** | Mass, strike intensity, inertia, handling inefficiency, complexity |
| **Magic Drain** | Amplification, reinforcement deficit, intensity, conductivity, complexity |
| **Structural Risk** | Stress/tolerance headroom, reinforcement usage, instability, anchor concentration |

### Critical Rules
- **No weapon classes** — all behaviour derives from topology, materials, mass, magic, character.
- Multi-finishing: only one selected per attack by default.
- Durability degradation rate increases with stress spikes, instability, complexity.
- All stats recalculate dynamically on any structural change.

---

## 8. Character Strength & Handling
A weapon's effective performance depends on **Character Strength relative to Weapon Handling Demand**.

- **Handling Ratio** = Strength / Handling Demand (continuous, no hard thresholds).
- Lower ratio → reduced damage, increased stamina cost, increased stress spike, reduced attack speed.
- **Extreme overload**: attack inhibition, movement interference (continuous scaling to near-unusable).
- Strength does NOT increase structural tolerance or reduce stress.
- Magic cannot compensate for poor handling — it holds the weapon together but can't swing it.

---

## 9. Complexity Scaling Model
Complexity is a **balancing force** with mechanical consequences.

### Contributors
Part count, major link count, augment density, graph depth, cycle count, magical throughput.

### Effects (Non-Linear Scaling)
- Increases instability growth rate.
- Increases durability degradation.
- Increases reinforcement energy cost.
- Increases handling demand.
- Increases stress sensitivity.

---

## 10. Effect Types & Conditions (Restrained System)
Effects enhance builds but **do not replace engineering**.

### Allowed Categories
| Category | Examples | Key Constraint |
|---|---|---|
| **Damage Modifiers** | Flat bonus, % amplification, armor pen, elemental overlay | Combined cap: ×1.50 total |
| **Status Effects** | Bleed, Burn, Slow, Stagger | Max 3 simultaneous, max 3 stacks |
| **Structural Effects** | Reduce reinforcement drain, reduce instability growth, increase tolerance | Cannot negate weakest-link or collapse |
| **Resource Effects** | Restore LF on hit, reduce stamina cost | Max 2% LF_max per hit |

### Resolution Order (Fixed)
1. Contact point → 2. Physical damage → 3. Strike intensity → 4. Magic amplification → 5. Damage mods → 6. Status effects → 7. Resource effects → 8. Impact stress → 9. Reinforcement → 10. Instability → 11. Structural failure → 12. Cascade.

---

## 11. Craft Quality
Two independent quality axes assigned at craft time, persistent and deterministic.

| Axis | Represents | Affects |
|---|---|---|
| **Material Quality (MQ)** 1–1000 | Purity, refinement, cohesion | Structural strength, density efficiency, durability, conductivity |
| **Assembly Quality (AQ)** 1–1000 | Precision, alignment, balance | Anchor tolerance, handling demand, reinforcement efficiency, edge precision |

- Determined by: crafter skill, equipment, material purity, optional magic infusion, complexity.
- Diminishing returns scaling. Quality enhances but never overrides physics.

---

## 12. Magical Lifeforce Resource
Character-owned finite energy pool powering all magical behaviour.

- **LF_current** ≤ **LF_max** (hard capped, diminishing returns scaling).
- Consumption: reinforcement drain, effect activation, passive drain (magic-dependent), amplification cost.
- Regeneration: continuous, reduced during combat, suppressed during exhaustion.
- **Exhaustion** at LF = 0: all magic deactivates, regen suppressed for cooldown, magic-dependent structures may collapse.

---

## 13. Crafting Flow Model (3 Stages)

| Stage | Input | Output |
|---|---|---|
| **1. Material Processing** | Raw resources + skill + equipment | Refined materials with MQ |
| **2. Part Fabrication** | Refined materials + blueprint + skill + equipment | Crafted parts with MQ + AQ |
| **3. Item Assembly** | Crafted parts + player layout choices | Assembled item (graph with all connections) |

- Live simulation preview required during assembly (mass, CoM, damage potential, magic drain, risk indicators).
- Validation gates before finalization.
- No weapon templates/recipes required.

---

## 14. Crafting Skill & Equipment

### Skills
- **Material Processing**: Metallurgy, Woodcraft, Alchemical Processing, Arcane Refinement.
- **Part Fabrication**: Smithing, Carving, Runecraft, Gemcutting, Assembly/Engineering.

### Character Aptitude (Innate)
- Physical Craft Aptitude, Precision Aptitude, Arcane Craft Aptitude.
- Raises ceilings, reduces penalties. Low aptitude characters rely on equipment quality.

### Crafting Equipment
- **Tools** (portable) and **Stations** (world objects).
- Stats: Precision, Refinement, Stability, Efficiency ratings.
- Stations are constructible via Part-Based Construction (engineered, not unlocked).
- Augmentable with runes, gems, stabilizers, amplifiers.

---

## 15. Hard Global Limits & Safety Constraints

### Structural Limits
| Limit | Value |
|---|---|
| Max Total Parts/Item | 96 |
| Max Structural Parts | 24 |
| Max Finishing Parts | 24 |
| Max Augment Parts | 48 |
| Max Major Links | 128 |
| Max Graph Depth | 12 |
| Max Cycles | 8 |
| Max Finishing per Anchor | 4 |

### Augmentation Limits
| Limit | Value |
|---|---|
| Max Augments per Part | 4 |
| Max Nesting Depth | 3 |
| Max Total Augments | 48 |

### Magic Limits
| Limit | Value |
|---|---|
| Max Active Amplifiers | 4 |
| Max Reinforcement Multiplier/Joint | 2.5× |
| Max Passive Drain to Equip | 25% LF_max/min |
| Instability Collapse Threshold | 900+ (of 0–1000) |

### Size & Mass
| Limit | Value |
|---|---|
| Max Part Scale | 4.0× |
| Max Bounding Dimension | 16 tiles |
| Max Item Mass | 500 units |

### Quality & Effects
| Limit | Value |
|---|---|
| MQ/AQ Range | 1–1000 |
| Max Strength Multiplier (MQ) | 1.35× |
| Max Durability Multiplier (MQ) | 1.50× |
| Max Handling Reduction (AQ) | −12% |
| Max Damage Multiplier (Effects) | 1.50× |
| Max On-Hit LF Restore | 2% LF_max |
| Max Status Effects/Item | 3 |
| Min Handling Ratio to Attack | 0.10 |
| Max Cascade Iterations | 32 |

---

## 16. Encumbrance
Total physical burden carried, layered on top of weapon Handling.

- **Encumbrance Ratio (ER)** = Total Carried Mass / Carry Capacity (continuous).
- Affects: movement speed, stamina regen, stamina cost, handling efficiency, magical regen (minor).
- Extreme ER (>2.0): near-immobility, dodge disabled, attack inhibited.
- Three burden axes: weapon mass, character strength, total carried load.

---

## 17. Persistence & Data Schema
- All storage via **JSON files** on disk, loaded into C# in-memory domain objects.
- **Definitions** (static): materials, parts, effects, skills, limits.
- **Instances** (runtime): characters, items (graphs), inventory, session state.
- Derived values **never persisted** — always recomputed on load.
- Schema versioning + deterministic migration from day one.
- Atomic writes (tmp + fsync + replace).

---

## 18. PvP Multiplayer Combat (Host-Authoritative)
- Host is **single source of truth** for all combat resolution.
- Clients send intents; host simulates and broadcasts delta events.
- PvP entry requires **validation gate** (hard limits, schema version, definition compatibility).
- Tick-based combat simulation.
- Deterministic randomness owned by host (contact selection, resistance rolls).
- Dispute-proof combat logging required.
- Optional stricter PvP caps (64 parts, 4 cycles, 3 augments/part).

---

## 19. Library Architecture (API Contracts)
Standalone C# library, pure core logic, no UI dependencies.

### Core Services
| Service | Purpose |
|---|---|
| `IDefinitionStore` | Load/access static definitions |
| `IValidationService` | Single validation pipeline (craft/equip/runtime/load/multiplayer) |
| `IMaterialProcessingService` | Stage 1: raw → refined materials |
| `IPartFabricationService` | Stage 2: materials → parts with MQ/AQ |
| `IItemAssemblyService` | Stage 3: parts → assembled item graph |
| `IDerivedStatsService` | Fast recomputation for UI and gameplay |
| `ICombatResolutionService` | Attack resolution with full event output |
| `IPersistenceService` | JSON load/save with migrations |
| `IMultiplayerIntegrityService` | P2P validation + state hashing |

### Event Model
All state changes emit structured events: PartAttached/Detached, CascadeResolved, DurabilityChanged, InstabilityChanged, StatusApplied/Expired, LifeforceChanged, StaminaChanged, etc.

### Item Lifecycle
Draft → Finalized → Invalid → Broken (explicit validated transitions).