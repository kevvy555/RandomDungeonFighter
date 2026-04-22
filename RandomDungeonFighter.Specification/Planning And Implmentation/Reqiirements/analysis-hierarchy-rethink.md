# Analysis 5 -- Object Hierarchy Rethink

> Response to the user's architectural rethink following Analysis 3 (Object System Unification).
> This document evaluates each idea, identifies strengths and risks, fills gaps, asks clarifying
> questions, and proposes a revised architecture that synthesises the user's vision with codebase
> realities.

---

## 1. Your Ideas — Evaluated One by One

### 1.1 FloorObject Needs Location Context (DungeonItem, SurfaceItem, SpaceItem)

**Your idea:** Objects on the floor could exist in a dungeon, on a celestial body surface, or in space. Should there be an abstraction layer so we can have `DungeonItem`, `SurfaceItem`, `SpaceItem`?

**Assessment: Mostly agree, but prefer composition over subclassing.**

The key insight is correct — a floor object on a dungeon tile has `DepthLevel` and `DungeonIndex`, while a surface object has a `SpatialCoordinate` in the universal grid, and a space object might be floating in a vacuum segment. These are genuinely different spatial contexts.

However, subclassing (`DungeonFloorObject`, `SurfaceFloorObject`, `SpaceFloorObject`) would lock in a fixed set of locations and create a parallel hierarchy problem. What if a dungeon connects to the surface (stairs up) and objects can roll between them? What about underwater dungeons that are technically "surface"?

**Recommendation:** Keep a single `FloorObject` but give it a **location discriminator** — a lightweight value that describes _where_ this object is:

```
FloorObject
    LocationContext : FloorLocationContext  (enum: Dungeon, Surface, Space, Interior)
    SpatialCoordinate Position              (universal grid position — works everywhere)
    int? DepthLevel                         (only populated for Dungeon)
    int? DungeonIndex                       (only populated for Dungeon)
```

This avoids subclassing, keeps a single collection to query, and the universe architecture (flat grid, metadata-based hierarchy) already gives us `SpatialCoordinate` for all locations. The optional fields cost almost nothing when null.

**Risk if subclassed:** Every service that handles floor objects (pickup, rendering, persistence, pathfinding queries) needs to switch on the subtype. With a discriminator + nullable fields, the data is flat and queryable.

---

### 1.2 Furniture as Storage Containers

**Your idea:** Furniture (chests, bookshelves, etc.) should be able to store items. They are containers.

**Assessment: Strongly agree. This is a missing concept in the current system.**

Currently furniture images exist (`Content/Images/Dungeon/Furniture/` — Anvil, Barrel, Bookshelf, Chair, Chest, etc.) but there is no domain model for furniture. The current storage model ties inventory to `CreatureEntity`, which means only creatures can hold things.

**What this needs:**
- An `IContainer` interface that anything with storage can implement
- `CreatureEntity` implements `IContainer` (a creature's backpack/pockets)
- A new `FurnitureEntity` (or similar) implements `IContainer`
- The `Inventory` class (or equivalent) becomes reusable and not creature-specific
- Containers have physical capacity (volume, weight limit, slot count — pick one or combine)

**Key question for you (Q1):** Should containers have physical volume limits (e.g. a small chest can only hold X litres), slot-count limits (e.g. a chest has 20 slots), weight limits, or some combination? This affects the `IContainer` interface design significantly.

> **RESOLVED (Q1):** Volume + weight. If too much weight is placed in a container, it is destroyed and becomes a scrap version of itself. This means `IContainer` needs `MaxVolume`, `MaxWeight`, and destruction triggers a spill + scrap event.

**Key question (Q2):** Can furniture be destroyed? If a chest is smashed, do its contents spill onto the floor? If so, furniture needs `IDamageable` too — which your "everything is a component" idea below might naturally provide.

> **RESOLVED (Q2):** Yes, furniture can be destroyed. Contents spill onto the floor as `FloorObject` instances. `FurnitureEntity` implements `IDamageable`. A `ContainerDestructionService` handles the spill pipeline.

> **RESOLVED (Q11):** When a container is destroyed (overweight or damage), it becomes a scrap item: same primary material, `IsScrap` flag set, weight halved. The scrap can be processed in the processing scene back into usable material at 90% yield (so 10kg container -> 5kg scrap -> 4.5kg material = 55% total recovery).

---

### 1.3

**Your idea:** Instead of a separate `CorpseEntity`, mark `CreatureEntity` as dead and keep using its body parts for rendering and continued dismemberment.

**Assessment: This is an excellent insight with some practical challenges.**

**Strengths:**
- Eliminates a whole class (`CorpseEntity`) and the data-transfer ceremony on death (copying loot IDs, chunks, etc.)
- Body parts already exist on the creature — no need to duplicate or create a separate visual
- Player can keep attacking a dead creature in exactly the same way as a living one (same damage model, same body parts, same wound progression)
- Hacking a corpse to bits means severing body parts in the same system, which naturally drops `FloorObject` body parts
- Saves memory — no duplication of sprite/rendering data

**Challenges that need solving:**

1. **AI cleanup:** A dead creature needs its AI state controller deactivated but the entity kept alive in the world. Currently `MonsterService` removes the `MonsterInstance` and creates a `CorpseEntity`. You would instead stop removing it and add an `IsDead` flag check to all AI/pathfinding queries. The `IsDead` property already exists on `CreatureEntity`.

2. **Corpse stacking:** The current `CorpseEntity` has `StackHeight` for LOS/pathfinding. This would need to move to a position-based query ("how many dead creatures at this tile?") rather than per-entity data.

3. **Carried loot:** Currently `CorpseEntity.CarriedItemIds` and `CarriedChunks` store what can be looted. If the creature IS the corpse, its existing `Inventory`/`Equipment`/resource storage already holds the loot naturally — you just "loot" a dead creature the same way you might trade with a living NPC. **This is actually simpler.**

4. **Performance:** Keeping full `CreatureEntity` objects in memory for every dead creature forever (spec says corpses persist) means potentially thousands of full creature objects. The current `CorpseEntity` is lighter. However, you could mitigate this by stripping unnecessary data on death (clear AI state, pathfinding data, stat controllers, etc.) and the memory difference is likely negligible compared to the simplification gained.

5. **Rendering:** A dead creature currently uses a single `DeadSpritePath`. With body parts still intact, you would render the body-part composition instead (which is more interesting visually and supports progressive dismemberment). This is more work for the renderer but a much better visual result.

**Recommendation: Proceed with this.** The simplification is substantial and the challenges are all solvable. The `CreatureEntity` already has `IsDead`. You would need:
- A `DeathState` on `CreatureEntity` (time of death, decay stage, etc.) to replace `CorpseEntity.Age/MaxAge`
- Queries that exclude dead creatures from AI/pathfinding/targeting
- Rendering changes to draw dead creatures using their body part composition

> **RESOLVED (Q9):** Corpses decay through three stages: **Fresh -> Rotten -> Skeleton**. This system will be implemented but gated behind a global `CanCorpsesRot` setting (default `false`) until appropriate textures are ready. `DeathState` gains a `DecayStage` enum and a `CorpseDecayService` advances the stage based on `TimeSinceDeath`. Rendering switches appearance per stage when the feature is enabled.

> **RESOLVED (Q13):** Decay timing uses **game time**, not real time. Fresh to Rotten: **3 game-days**. Rotten to Skeleton: **2 game-months (~60 game-days)**. Game time runs at a configurable multiplier (default 10x real time). No environmental factors affect decay speed yet. This requires a new `GameTimeService` as a foundational system.

---

### 1.4

**Your idea:** A creature is made from components (body parts). An item is made from components (item parts). Both should derive from the same base. So we'd have:
- `Items` — inherits a component, made from parts, non-living
- `Creatures` — inherits a component, made from body parts, living

**Assessment: The concept is sound but "inherits a component" is the wrong framing. What you're describing is "implements IComposite".**

Here's the critical distinction:

- A **component** is a single piece (a blade, an arm, a skull)
- A **composite** is the assembled whole (a sword, a creature)

A creature does not _inherit from_ a component — it is _composed of_ components. This is classic GoF composition. The existing `IComposite<T>` interface already models this:

```csharp
public interface IComposite<T> where T : IPhysical
{
    IReadOnlyList<T> Components { get; }
}
```

`CreatureEntity` already implements `IComposite<BodyPartComponent>`. What's missing is that `ItemInstance` does NOT implement `IComposite<ItemPartComponent>` — it stores parts in a `Dictionary<EntityId, ItemPartComponent>` but doesn't expose the interface.

**What unifies them is the composite pattern, not inheritance from ComponentObject.**

Here's what I think you're really getting at:

```
Both creatures and items are:
  - Made of physical components (body parts or item parts)
  - Their mass is the sum of component masses
  - Their physical properties are aggregates of component properties
  - They can be damaged, and damage targets individual components
  - When a component is destroyed/severed, it can become a floor object
```

This is `IComposite<ComponentObject>` at work, not inheritance from `ComponentObject`.

**Why not inherit from ComponentObject:**
- A creature is not a component of something larger (usually). It IS the top-level thing.
- An assembled sword is not a component — it is the assembled product.
- `ComponentObject` has `Transform3D` (position relative to parent) — a top-level creature doesn't have a parent to be relative to.
- `ComponentObject` has `DefinitionId` for the part definition — a creature doesn't have a single part definition.

**Recommendation:** Keep `ComponentObject` as the base for parts. Make both `CreatureEntity` and `ItemInstance` implement `IComposite<ComponentObject>` (or a refined version). This gives you the shared "made of components" contract without forcing inappropriate inheritance.

---

### 1.5 Body Parts and Item Parts as the Building Blocks

**Your idea:** Body parts make up living things (flowers, creatures). Item parts make up non-living complex objects.

**Assessment: Agree with a nuance.**

The distinction between "organic component" and "crafted component" is real and useful:
- Body parts have: wound state, bleed rate, tissue layers, joint type, regeneration
- Item parts have: material quality (MQ), assembly quality (AQ), crafting-specific transforms

But they share: dimensions, material, mass, durability, instability, transform (from `ComponentObject`).

The current hierarchy (`ComponentObject -> BodyPartComponent / ItemPartComponent`) already captures this correctly.

**Extension for your flower example:** A flower's petals, stem, leaves would be `BodyPartComponent` instances — they're organic, they grow, they can wilt (analogous to wound state). This works already. The `SpeciesDefinition` + `SpeciesBodyGenerator` pattern could generate plant body plans as easily as creature body plans.

**One thing to watch:** You mentioned flowers and creatures sharing body parts. If the intent is that "all organic life uses body parts", the `BodyPartType` enum would need extending beyond anatomy (Head, Torso, Arm, etc.) to include botanical types (Stem, Petal, Root, Leaf). That's a naming issue more than an architecture issue.

> **RESOLVED (Q8):** Not extending `BodyPartType` to botanical types at this time. Can be added later without structural impact.

---

### 1.6 Materials — Simple Objects, Multi-Material Composition

**Your idea:** Materials are simpler objects. An ore chunk is rock + iron. An arm is meat + bone. A refined iron blade is pure iron. An unrefined iron blade is iron + impurities.

**Assessment: This is a deep and important insight that the current system partially supports but doesn't fully model.**

**What exists today:**
- `PhysicalBase.MaterialId` — every physical object has ONE material
- `MaterialDef` — defines a single material's properties (density, strength, etc.)
- `ResourceChunkEntity` — a physical chunk with ONE `MaterialId`, plus `Purity` (0-1) and `Yield` (0-1)
- `BodyPartComponent` — has ONE material (e.g. `mat_flesh`)
- `ItemPartComponent` — has ONE material (e.g. `mat_iron`)

**The gap:** Nothing models multi-material composition at the component level. An arm isn't "meat + bone" — it's just `mat_flesh`. Iron ore isn't "rock + iron" — it's `mat_iron_ore` at `Purity 0.7`.

**The current workaround:** Purity is a proxy for multi-material. Iron ore at 70% purity implicitly means "70% iron, 30% something else (rock/impurities)". When you process it, `Yield` determines how much useful material you extract. This is simpler but less realistic.

**Your vision would require a MaterialComposition model:**

```
MaterialComposition
    List<MaterialLayer> Layers
        MaterialLayer
            DefinitionId MaterialId
            double Proportion   (0.0-1.0, must sum to 1.0)

Examples:
    Iron Ore:       [{mat_rock, 0.3}, {mat_iron, 0.7}]
    Pure Iron:      [{mat_iron, 1.0}]
    Arm:            [{mat_flesh, 0.7}, {mat_bone, 0.3}]
    Unrefined Blade:[{mat_iron, 0.85}, {mat_rock, 0.15}]
```

**This would replace `PhysicalBase.MaterialId` with `PhysicalBase.Composition`.**

**Impact assessment:**

| Aspect | Impact |
|--------|--------|
| Mass calculation | Changes from `Density(MaterialId) * Volume` to `Sum(Density(layer.MaterialId) * layer.Proportion) * Volume` |
| Material display | UI shows "Iron Ore (70% iron, 30% rock)" instead of just "Iron Ore" |
| Crafting/processing | Processing separates layers — smelting iron ore extracts the iron layers |
| Body damage | Damage resolution considers tissue layers (already partially modelled via `BodyPartTissue` enum) |
| Item parts | A blade could be made of a specific alloy composition |
| Persistence | More data per object (list vs single ID) |
| Definition system | Materials remain single substances. Compositions are on instances. |
| Migration | **Every** `MaterialId` reference becomes a `MaterialComposition` — very wide-reaching change |

**Key question (Q3):** Is multi-material composition needed right now, or can you live with the current purity-as-proxy model for MVP and add composition later? The architecture can be designed to support it, but implementing it touches every physical object in the system.

> **RESOLVED (Q3):** Not needed in this revamp phase. Design to support it so the architecture leaves room, but do not implement. Keep single `MaterialId` and purity-as-proxy.

**Key question (Q4):** For body parts specifically — the `BodyPartTissue` enum (`Skin, Flesh, Bone`) already exists on `BodyPartComponent.Tissues`. Should tissues map to materials (Skin -> mat_skin, Flesh -> mat_flesh, Bone -> mat_bone) as part of the composition? This would let damage calculations say "the blade hit bone" rather than just "the blade hit flesh".

> **RESOLVED (Q4):** Yes, this makes sense. Tissue-to-material mapping is confirmed. Each `BodyPartTissue` value maps to a `MaterialDef`. This enables damage resolution to check material hardness per tissue layer (e.g. blade hits bone = high hardness, blade hits flesh = low hardness).

---

### 1.7 Stored Items — Storage Belongs to Containers, Not Creatures

**Your idea:** Storage should be defined by containers (chest, backpack, leg bag), not by the creature itself. A creature carries things because they're wearing a container (backpack, belt pouch).

**Assessment: This is thematically excellent and architecturally clean, but has significant gameplay implications.**

**What this means:**
- A creature with no containers can't carry anything (or has pockets as a built-in "container" with tiny capacity)
- A backpack is an `Item` that implements `IContainer`
- Equipment slots include container slots (back, belt, etc.)
- Total carry capacity = sum of all equipped containers' capacity + maybe "hands" for 1-2 items
- Losing your backpack means losing everything in it

**Strengths:**
- Realistic and creates interesting gameplay (find a bigger bag = carry more)
- Container items become valuable loot
- Encumbrance naturally emerges from container weight limits
- Different container types (pouch = small/fast access, chest = large/slow) add tactical choice

**Risks:**
- Early game feels restrictive if the player starts with no containers
- Every "pick up item" action now requires "which container does it go in?" — UI complexity
- Save/load complexity increases (container hierarchies)
- Drop backpack = drop everything in it — could be frustrating if accidental

**Key question (Q5):** Does the player always have a "body" container (pockets, hands) that can't be dropped? Or is literally all storage via equipped items?

> **RESOLVED (Q5):** Hands only. Each hand can hold one item, but only if that hand does not have an equipped item. No pockets. This means a creature with no container items and occupied hands literally cannot pick up more items — finding a bag becomes meaningful gameplay.

**Key question (Q6):** Can containers nest? A chest contains a pouch contains a gem? If yes, how deep?

> **RESOLVED (Q6):** Yes, containers can nest infinitely in principle. Hard limit of 10 levels to prevent crashes. Preferred real-world example: Chest -> Backpack -> Pouch (3 levels). `ContainerService.TryAdd` validates combined depth on insertion.

> **RESOLVED (Q12):** Hand slot count equals the number of hands the species has, defined in `SpeciesDefinition.HandCount`. Species with zero hands (e.g. spiders) get zero slots and cannot hold anything.

> **RESOLVED (Q15):** You cannot add items to a container while it is inside another container — it must be taken out first. When a container is placed into a parent, its total weight at that moment is what the parent tracks. If that weight exceeds the parent's limit, the parent breaks immediately. No retroactive weight cascade.

---

### 1.8

**Your idea:** Equipment is a special type of stored item that the player wears and it affects attributes.

**Assessment: Agree. This refines the model.**

Currently `Equipment` is `Dict<EquipmentSlot, EntityId>` — just a slot-to-ID binding. The item itself knows nothing about "being equipped". Your idea suggests:

- An `IWearable` interface (or `IEquippable`) for items that can be equipped
- Equipped items can modify creature stats (strength, defence, etc.)
- This is a property of the item, not the slot

This aligns well with the component model — if a sword has parts, some parts might provide stat bonuses. The aggregate of part bonuses = the item's equipment effect.

---

### 1.9 Simple vs Complex Object Layers

**Your idea:** Some objects are simple (resource chunks, scattered body parts) and don't need full detail until picked up. Others are complex (items, creatures). There should be a simple base for world representation and a complex layer for detail.

**Assessment: This is essentially the deferred-detail / proxy pattern from Analysis 3, but you're framing it as a permanent architectural split rather than a lifecycle transition.**

I think you're saying:

```
SimpleWorldObject (lightweight, on the floor)
    - Has spatial position (shared with WorldEntity)
    - Has basic identity (what is it, what does it look like)
    - Might have specialist details (body part species, ore purity)
    - Does NOT need the full complexity until interacted with

ComplexObject (in inventory, being used)
    - Has full component structure
    - Has full physical properties
    - Has stat calculations, durability, etc.
```

**This is a strong pattern.** The key question is whether "simple" and "complex" are:
1. **Different classes** (a FloorObject is converted to a different type on pickup)
2. **Different states of the same class** (an object starts lightweight and "hydrates" on interaction)

Option 1 is simpler to reason about but requires a conversion step. Option 2 is more elegant but more complex to implement (lazy loading, null checking for unhydrated fields).

**Recommendation:** Option 1. A `FloorObject` is a data bag that gets converted to the appropriate `IHoldable` type on pickup. Clean, testable, no hidden state.

> **RESOLVED (Q10):** Examining a floor object is supported. This temporarily hydrates the object to show detail without picking it up. Behaviour is case-by-case depending on the item type. A `FloorExamineService` returns a transient `FloorObjectDetail` value object for the UI — read-only, discarded after the panel closes. This does not permanently upgrade the floor object's complexity.

---

## 2. Gaps

### 2.1 Where Does PhysicalBase Sit Now?

In your model, both creatures and items are composites of components. But `PhysicalBase` currently provides dimensions and material for individual objects. If everything is a composite, `PhysicalBase` still makes sense as the base for **components** (body parts, item parts, resource chunks), but composites (creatures, items) should compute their physical properties from their components.

Currently:
- `CreatureEntity` extends `WorldEntity` extends `GameEntity` extends `PhysicalBase`
- `CreatureEntity.Mass` is already overridden to sum body part masses

The problem: `CreatureEntity` inherits `Width/Height/Depth/MaterialId` from `PhysicalBase`, but a creature doesn't have a single material or simple dimensions — it's a composite. These inherited fields are misleading.

**Recommendation:** `PhysicalBase` should remain the base for **atomic physical objects** (components, resource chunks). Composite objects (`CreatureEntity`, assembled items) should implement `IPhysical` for mass/volume but get their values from component aggregation, not from inherited fields.

This is a significant change from the current hierarchy. `CreatureEntity` would no longer extend `PhysicalBase` directly — it would extend a `WorldEntity` that doesn't require `PhysicalBase`, and implement `IPhysical` via composition.

### 2.2 The `GameEntity` Problem

`GameEntity` currently provides `Id`, `Name`, `Health`, `Durability`, `IsActive`. If creatures no longer inherit from `PhysicalBase -> GameEntity -> WorldEntity`, where do these identity fields go?

**Recommendation:** Split `GameEntity` into:
- `IIdentifiable` — `EntityId Id`, `string Name`, `bool IsActive`
- `IWorldPresence` — `SpatialCoordinate Position`, `float Rotation`, `float Scale`, `bool IsVisible`
- Health/durability belong on `IDamageable` (already partially there) or specific types

This makes the system more compositional and less inheritance-heavy.

### 2.3 Persistence Impact

Every structural change to the entity hierarchy affects serialisation. The current save system stores:
- `CreatureEntity` data (including body parts, inventory, equipment, resource chunks)
- `ItemInstance` data (via `ItemStorageService` / `IItemStore`)
- `CorpseEntity` and `DroppedItemEntity` data (via `CelestialBodyState`)

Merging corpses into creatures means all "dead creatures" need to be serialised as full entities. Moving storage to containers means container-item relationships need persistence. Multi-material composition adds per-object data.

**Key question (Q7):** Is save-game backward compatibility important, or is this a clean break?

> **RESOLVED (Q7):** Clean break. No backward compatibility needed. Old saves will not load. This removes the need for any migration/conversion code and simplifies all structural changes.

### 2.4

Several of your ideas (corpse = dead creature, simple floor objects) change what the renderer needs. Currently the renderer has hard-coded paths for each visual type. With a unified object model, the renderer needs a way to look at any object and decide how to draw it.

**Recommendation:** An `IRenderHint` interface or a `VisualDescriptor` on objects that tells the renderer what assets to use, without the renderer knowing the domain model.

---

## 3. Revised Architecture Proposal

Taking your ideas, filling the gaps, and making pragmatic trade-offs, here is the proposed model:

### 3.1 Layer 1 — Physical Foundation (atomic objects)

```
PhysicalBase (abstract, IPhysical)
    Width, Height, Depth, MaterialId
    Mass = Density * Volume (single material)

    ComponentObject (abstract) : PhysicalBase
        ComponentId, DefinitionId, Durability, Instability, Transform3D

        BodyPartComponent : ComponentObject
            PartType, Tissues, WoundState, BleedRate, JointType

        ItemPartComponent : ComponentObject
            MQ, AQ, Transform2D

    ResourceChunkEntity : PhysicalBase, IWorldPresence, IDamageable
        Purity, Yield, SurfaceHardness
```

**Change from current:** `ResourceChunkEntity` no longer goes through `GameEntity -> WorldEntity`. It implements `IWorldPresence` directly. It's an atomic physical object, not an entity with Health/Name/etc.

### 3.2 Layer 2 — World Presence (things that exist in the world)

```
IIdentifiable
    EntityId Id, string Name, bool IsActive

IWorldPresence
    SpatialCoordinate Position
    float Rotation, Scale
    bool IsVisible

IComposite<T> where T : IPhysical
    IReadOnlyList<T> Components

IDamageable
    double SurfaceHardness, CurrentHealth
    ApplyDamage(DamagePacket)

IContainer                                   ** UPDATED (Q1, Q6) **
    double MaxVolume                         (litres)
    double MaxWeight                         (kg)
    double CurrentVolume                     (sum of contents)
    double CurrentWeight                     (sum of contents, cascades from nested)
    int NestingDepth                         (how deep this container is in a parent chain)
    bool TryAdd(EntityId)                    (rejects if volume/weight/depth exceeded)
    bool Remove(EntityId)
    IReadOnlyList<EntityId> Contents
    --- Destruction ---
    On overweight: container destroyed -> becomes scrap, contents spill as FloorObjects
    Nesting hard limit: 10 levels (validated on TryAdd)
```

> **Tissue-Material Mapping (Q4):** `BodyPartTissue` enum values (Skin, Flesh, Bone) each map to a `MaterialDef`. Damage resolution can now check material hardness per tissue layer.

### 3.3 Layer 3 — Composite Entities (assembled things)

```
CreatureEntity : IIdentifiable, IWorldPresence, IComposite<BodyPartComponent>, IDamageable
    SpeciesId, BloodState, Stats
    IsDead (existing)
    HandSlots (count = SpeciesDefinition.HandCount)  ** UPDATED (Q5, Q12) **

    --- Body Part Containment (Q36, Q45) ---
    Body parts form a tree: external parts contain internal organs.
    Head -> [Brain, Eyes], Torso -> [Heart, Lungs x2, Liver, Kidneys x2, Stomach]
    Organ count is species-defined (a creature may have 3 hearts or no kidneys).
    Organ types are extensible — a monster may have unique organs with special abilities.

    DeathState (replaces CorpseEntity)               ** UPDATED (Q9, Q13) **
        double DeathGameTime                         (game-seconds when died, from GameTimeService)
        DecayStage Stage                             (Fresh, Rotten, Skeleton)
        float FacingAngleAtDeath
        uint BloodColorPacked

    DecayStage (enum)                                ** NEW (Q9) **
        Fresh       — just died, normal appearance
        Rotten      — decomposing, visual change (after 3 game-days)
        Skeleton    — bones only, further visual change (after 2 game-months)

    CorpseDecayService                               ** UPDATED (Q9, Q13) **
        Uses GameTimeService for elapsed time (not real time)
        Gated by global setting: CanCorpsesRot (default false)
        Timing: FreshToRottenGameDays = 3, RottenToSkeletonGameDays = 60

BodyPartComponent (UPDATED Q36, Q44, Q45, Q48)
    --- Existing ---
    PartType, Tissues, WoundState, BleedRate, JointType, SpritePathTemplate
    --- New: Containment ---
    EntityId? ParentBodyPartId                       (null for root parts like Head, Torso)
    List<EntityId> ChildOrganIds                     (organs contained within this part)
    --- New: Wear State (Q32, Q33, Q34, Q38, Q48) ---
    List<WornItemEntry> WornItems                    (items currently worn on this body part)
    EntityId? HeldItemId                             (only for Holdable body parts — Hand)
    --- Capabilities are data-driven per species (Q48) ---

WornItemEntry                                        ** NEW (Q32, Q33, Q38) **
    EntityId ItemId                                  (the worn item's ID)
    EntityId ItemPartId                              (the specific armour part covering this body part)
    int LayerIndex                                   (0 = innermost, higher = outermost)
    MaterialCategory MaterialCat                     (Cloth, Leather, Metal, etc.)

OrganDefinition                                      ** NEW (Q36, Q45) **
    BodyPartType OrganType                           (Heart, Brain, Lung, Liver, Kidney, Stomach, + extensible)
    int Count                                        (species-defined — 2 lungs, 1 brain, etc.)
    BodyPartType ContainedIn                         (which external part contains this organ)
    bool IsVital                                     (damage causes death or death timer)
    double? DeathTimerSeconds                        (null = instant death, 5.0 = heart, 30.0 = lungs, etc.)
    --- Extensible: a monster-specific organ adds its own definition ---

AssembledItem : IIdentifiable, IComposite<ItemPartComponent>   ** UPDATED (Q28, Q41, Q42, Q43) **
    (this is ItemInstance, potentially renamed)
    Parts graph, Connections, StressState, MagicState
    LifecycleState (Active, Damaged, Destroyed)      ** UPDATED (Q1) **
    bool IsScrap                                     ** NEW (Q11) **
    Mass/Volume/Dimensions computed from parts
    --- New: World Placement + Capability Tags (Q28, Q41, Q42) ---
    bool IsPlaceable                                 (can be set in world as furniture)
    bool IsWearable                                  (can be equipped on body parts)
    IWorldPresence? WorldPresence                    (populated only when placed in world)
    --- A chest: IsPlaceable=true, IsWearable=false, has container-capable parts ---
    --- A backpack: IsPlaceable=true, IsWearable=true, has container-capable parts ---
    --- A sword: IsPlaceable=false, IsWearable=false (it is holdable, not wearable) ---

    --- Equip Modes for Multi-Part Items (Q43) ---
    EquipMode (enum)                                 ** NEW (Q43) **
        Individual   — equip each part one at a time
        Separable    — equip as one action, parts can be individually removed later
        Inseparable  — equip as one action, parts cannot be separated without breaking
    --- Example: full plate armour = Separable (unstrap hand guard independently) ---
    --- Example: magic cloth suit = Inseparable (tearing arm section damages it) ---
    --- Example: individual bracers = Individual (each is a standalone item) ---

    --- Container Capability from Parts (Q26, Q28, Q29, Q30, Q31) ---
    Container capacity emerges from container-capable ItemPartComponents.
    Not all parts are container-capable — a table leg holds nothing, a chest cavity does.
    Each container-capable part is a separate Compartment with independent volume/weight.
    Compartments are accessed individually (Q29), not pooled.
    Detachable compartments (Q31): IsDetachable flag — advanced crafting skill.
    --- Example: Backpack main body (20L, 10kg) + left pouch (5L, 2kg) + right pouch (5L, 2kg) ---
    ---   = 3 compartments, each with independent limits, accessed separately ---

Compartment                                          ** NEW (Q26, Q29, Q30, Q31) **
    EntityId SourcePartId                            (which ItemPartComponent provides this compartment)
    string DisplayName                               (e.g. "Main Pouch", "Left Side Pocket")
    double MaxVolume
    double MaxWeight
    List<EntityId> Contents
    bool IsDetachable                                (Q31 — requires advanced crafting skill to create)
    --- Detaching creates a standalone container item from the part ---

GameTimeService                                      ** NEW (Q13) **
    double TotalGameSeconds                          (accumulated since world creation)
    double GameTimeMultiplier = 10.0                 (configurable — game runs 10x real time)
    double DeltaGameTime                             (realDelta * multiplier per frame)
    --- 1 game-day = 86400 game-seconds = 8640 real seconds at 10x ---
    --- 1 game-month = 30 game-days ---
    ToGameDays(gameSeconds) double
    ToGameMonths(gameSeconds) double
    HasElapsed(startGameSeconds, durationGameDays) bool
    --- Must be persisted in save files ---
```

**Note (Q28, Q42):** `AssembledItem` now optionally has `IWorldPresence`. When placed in the world (furniture, a backpack set on the ground), it has world coordinates. When carried or stored, `WorldPresence` is null. A backpack on a dungeon floor IS a functional container — other creatures can open it and take items. On dungeon generation, placed containers start as lightweight `PlacedObject` proxies and are hydrated with random contents when first opened (Q42).

**Note (Q5, Q12):** A creature's `HandSlots` are NOT `IContainer`. Each hand holds exactly one item — either equipped (weapon/tool) or held (loose item). A hand cannot hold both. Hand count is driven by `SpeciesDefinition.HandCount` — species with no hands cannot hold anything.

**Note (Q11):** When an `AssembledItem` (specifically a container) is destroyed by overweight, it becomes a scrap `PlacedObject` with `IsScrap = true`, same material, weight halved. Scrap can be processed back into material at 90% yield.

**Note (Q28):** `FurnitureEntity` is eliminated as a separate class. Furniture is an `AssembledItem` with `IsPlaceable = true` and container-capable parts. A chest is crafted the same way as a sword — combine parts at a workbench (Q25). Furniture parts can be damaged/destroyed independently (Q27) — destroy a table leg and the table collapses, same pattern as severing a creature's limb.

**Note (Q43):** Three equip modes exist for multi-part items: **Individual** (equip each part separately — individual bracers), **Separable** (equip as one action, can unstrap individual parts later — full plate armour), **Inseparable** (equip as one action, cannot separate without breaking — magic cloth suit). The equip mode is defined on the item's assembly, not per-part.

### 3.4 Layer 4 — Equipment, Armour, and Containers ** MAJOR UPDATE (Q24–Q48) **

```
HandSlot                                             ** UPDATED (Q5, Q12) **
    int SlotIndex
    EntityId? EquippedItemId                         (weapon/tool in this hand)
    EntityId? HeldItemId                             (loose item being carried)
    --- Rule: exactly one of EquippedItemId or HeldItemId can be set, or both null ---
    --- Count = SpeciesDefinition.HandCount (humanoid = 2, spider = 0, octopoid = 8) ---
    --- Species with 0 hands cannot hold anything (Q12) ---

> **RESOLVED (Q18):** Zero-hand species cannot interact with floor objects at all — no picking up, no equipping. Pickup and equipment services both gate on `HandSlots.Count > 0`.

--- FurnitureEntity ELIMINATED (Q28) ---
Furniture is now an AssembledItem with IsPlaceable = true and container-capable parts.
See Layer 3 for AssembledItem with IWorldPresence, IsPlaceable, IsWearable flags.
A chest, table, or shelf is crafted the same way as a weapon (Q25).
Parts can be damaged independently — destroy a table leg and the table collapses (Q27).
FurnitureEntityDto is replaced by ItemDto with IsPlaceable flag.

--- WearableContainer REVISED (Q26, Q29, Q30, Q31) ---
WearableContainer is no longer a separate subclass of AssembledItem.
A wearable container is simply an AssembledItem with:
  IsWearable = true + container-capable parts (Compartments).
Container capacity emerges from parts, not flat top-level MaxVolume/MaxWeight.
Each container-capable part is a separate Compartment (see Layer 3).
  --- Nesting: can contain other containers up to depth 10 ---
  --- RULE (Q15): cannot add items to a container while it is inside another container ---
  --- Weight is snapshot-at-insertion: parent records child's total weight when placed in ---
  --- On overweight at insertion: parent breaks immediately (Q15) ---
  --- On overweight (standalone): destroyed, becomes scrap (IsScrap, weight/2), contents spill (Q11) ---

--- BODY-PART-BASED EQUIPMENT (Q32–Q35, Q38, Q39, Q48) ---
--- Replaces the EquipmentSlot enum entirely ---

BodyPartWearCapability                               ** NEW (Q34, Q48), UPDATED (Q55, Q59) **
    --- Data-driven per species + body part type (Q48) ---
    BodyPartType PartType
    bool CanWear                                     (helmet on head, glove on hand)
    bool CanHold                                     (sword in hand — only holdable parts)
    int MaxRingSlots                                 (per-finger, configurable — long fingers = more Q47)
    int MaxWearSlots                                 (total wear layer capacity for this body part)
    --- NOTE (Q55): BodyPartWearCapability no longer specifies MaterialCategoryGroup ---
    --- The MATERIAL determines how many layer slots it consumes, not the body part or species ---
    --- A body part defines MaxWearSlots (total capacity). Each equipped item consumes ---
    ---   slots based on its material's MaterialCategoryGroup (Q59 — FIXED numeric costs): ---
    ---   Cloth/Fur/Silk (LightLayer group) = consumes 1 slot ---
    ---   Leather/Wood (MediumLayer group) = consumes 2 slots ---
    ---   Metal/Stone/Crystal/Bone (HeavyLayer group) = consumes 3 slots ---
    --- DEFAULT: MaxWearSlots = 6, configurable per species/body part (Q59, Q63, S8) ---
    ---   Each species definition can override MaxWearSlots for any body part type ---
    ---   Larger creatures may have more slots; smaller creatures may have fewer ---
    --- This allows flexible combinations (using default 6): ---
    ---   6 cloth (6 slots), 3 leather (6 slots), 2 metal (6 slots) ---
    ---   3 cloth (3) + 1 metal (3) = 6/6 full ---
    ---   1 cloth (1) + 1 metal (3) = 4/6 used ---
    ---   1 cloth (1) + 1 leather (2) + 1 metal (3) = 6/6 full ---
    ---   2 cloth (2) + 2 leather (4) = 6/6 full ---
    --- No "all remaining" concept — every material has a fixed integer cost (Q59) ---
    --- Examples (default MaxWearSlots=6) ---
    --- Hand: CanWear=true, CanHold=true, MaxRingSlots=0, MaxWearSlots=6 ---
    --- Finger: CanWear=false, CanHold=false, MaxRingSlots=2 (configurable Q47) ---
    --- Head: CanWear=true, CanHold=false, MaxWearSlots=6 ---
    --- Brain: CanWear=false, CanHold=false (internal organ — no equipment) ---
    --- Tail (species A): CanWear=true, CanHold=true (prehensile tail), MaxWearSlots=6 ---
    --- Tail (species B): CanWear=true, CanHold=false (non-prehensile tail), MaxWearSlots=6 ---
    --- Species variation examples (Q63): ---
    --- Dragon torso: MaxWearSlots=9 (massive frame, more layering capacity) ---
    --- Fairy arm: MaxWearSlots=3 (tiny limb, limited layering) ---
    --- Human torso: MaxWearSlots=6 (default) ---

WearLayerConfig                                      ** UPDATED (Q32, Q38, Q46, Q55, Q59) **
    --- MOVED to MaterialDefinition (Q55) ---
    --- Each material type declares its own MaterialCategoryGroup ---
    --- The material itself determines how many layer slots it consumes ---
    --- This is NOT per body part or per species — it is per material type ---
    MaterialCategoryGroup Group                       (which group this material belongs to)
    int SlotsConsumed                                 (how many wear slots this material uses — FIXED integer, Q59)
    --- Material assignments (Q59 — ALL FIXED COSTS, no "all remaining"): ---
    ---   LightLayer group (thin/flexible): Cloth, Fur, Silk — consumes 1 slot ---
    ---   MediumLayer group (moderate bulk): Leather, Wood — consumes 2 slots ---
    ---   HeavyLayer group (bulky/rigid): Metal, Stone, Crystal, Bone — consumes 3 slots ---
    --- Groups are configurable — new materials are assigned to a group in their definition ---
    --- Per body part limits (Q38): full arm metal armour consumes 3 slots each on ---
    ---   UpperArm, LowerArm, AND Hand simultaneously ---
    --- Layering example: body part with MaxWearSlots=6 (Q59) ---
    ---   Cloth shirt (1 slot) + leather vest (2 slots) = 3/6 used ---
    ---   Metal breastplate (3 slots) = 3/6 used ---
    ---   Cloth shirt (1 slot) + metal breastplate (3 slots) = 4/6 used ---
    ---   Cloth shirt (1) + leather vest (2) + metal breastplate (3) = 6/6 full ---
    ---   6 cloth layers = 6/6 full ---
    ---   2 metal plates = 6/6 full ---
    --- EQUIP-ORDER CONSTRAINT (S5): items must be equipped innermost-layer-first ---
    ---   Cloth (LightLayer) first, then leather (MediumLayer), then metal (HeavyLayer) ---
    ---   Cannot put cloth on top of metal — enforces physical layering logic ---

MaterialCategoryGroup                                ** UPDATED (Q46, Q55, Q59, S10) **
    string GroupName                                 (e.g. "LightLayer", "MediumLayer", "HeavyLayer")
    int SlotsConsumed                                (FIXED integer — 1, 2, or 3. No "all remaining" concept Q59)
    int LayerOrder                                   (equip/unequip ordering — S10)
    List<MaterialCategory> Members                   (which material categories belong to this group)
    --- Groups are data-driven, not hard-coded. New groups can be added. ---
    --- A material definition declares which group it belongs to (Q55). ---
    --- The material itself determines layerability, not the species or body part (Q55). ---
    --- RENAMED (Q59): SingleLayer -> HeavyLayer, DoubleLayer -> MediumLayer, TripleLayer -> LightLayer ---
    ---   Names now reflect slot COST, not layer COUNT: ---
    ---   LightLayer (cost 1, LayerOrder 1): Cloth, Fur, Silk — thin/flexible, stackable ---
    ---   MediumLayer (cost 2, LayerOrder 2): Leather, Wood — moderate bulk ---
    ---   HeavyLayer (cost 3, LayerOrder 3): Metal, Stone, Crystal, Bone — bulky/rigid ---
    --- LayerOrder (S10): integer used by EquipService for equip/unequip ordering ---
    ---   Equip: lower LayerOrder first (innermost). Unequip: higher LayerOrder first (outermost). ---
    ---   Data-driven — avoids hard-coded group comparisons. Scales with new groups ---
    ---   (e.g. future UltraHeavyLayer could be LayerOrder 4, cost 4) ---
    --- With default MaxWearSlots=6 (Q59, Q63), this allows rich combinations without special rules ---

--- MULTI-COVERAGE ARMOUR (Q35, Q38, Q39, Q43) ---

Wearable items define which body parts they cover via their assembly parts.
Each armour ItemPartComponent has a CoveredBodyPartType.
Multi-coverage items (full arm armour) are made from multiple parts,
each covering a different body part.

ArmourPartCoverage (on ItemPartComponent)            ** NEW (Q35, Q39), UPDATED (S3) **
    BodyPartType CoveredPart                         (which body part this part protects)
    double ProtectionValue                           (derived from material hardness + thickness)
    EntityId ItemPartId                              (reference to the owning armour part — S3)
    --- ItemPartId allows checking if the specific covering part is intact (S3) ---
    --- For Inseparable items: if ItemPartId's part is destroyed, coverage is lost ---
    ---   but the rest of the item remains wearable (Q53) ---
    --- The part's material determines protection type: ---
    ---   Cloth: stops Scratch, not Cut/DeepWound ---
    ---   Leather: stops Scratch and Cut, not DeepWound ---
    ---   Metal: stops all wound types ---
    --- Items degrade when absorbing damage (Q33). At durability 0, ---
    ---   item breaks -> reported in DamageReport (Q62, S9). ---
    ---   CombatOutcomeProcessor creates scrap PlacedObject and exposes body part. ---

EquipService                                         ** NEW (replaces Equipment class), UPDATED (S5, Q61, S10) **
    Equip(creature, item, targetBodyParts[])
    --- Validates: all target body parts have CanWear, material layer slots available ---
    --- EQUIP-ORDER CONSTRAINT (S5): items must be equipped innermost-layer-first ---
    ---   Uses MaterialCategoryGroup.LayerOrder for comparison (S10) ---
    ---   Lower LayerOrder first: LightLayer (1) before MediumLayer (2) before HeavyLayer (3) ---
    ---   Cannot put cloth on top of metal — enforces physical layering logic ---
    ---   EquipService rejects equip if a lighter-layer item would be placed outside a heavier one ---
    --- For Separable assemblies: root part equips to primary body part, ---
    ---   child parts auto-attach to their CoveredBodyPartType targets ---
    --- For Inseparable assemblies: same auto-attach, but individual removal is blocked ---
    --- For Individual items: single part equips to single body part ---
    Unequip(creature, itemId)
    --- UNEQUIP-ORDER CONSTRAINT (Q61): strict reverse — outermost layer first ---
    ---   Uses MaterialCategoryGroup.LayerOrder for comparison (S10) ---
    ---   Higher LayerOrder first: HeavyLayer (3) before MediumLayer (2) before LightLayer (1) ---
    ---   Player must manually remove in correct order — no auto-cascade ---
    ---   EquipService rejects unequip if an outer-layer item is still present above the target ---
    ---   Symmetric with equip-order (S5): equip inner-first, unequip outer-first ---
    --- For Separable: can unequip individual parts ---
    --- For Inseparable: unequips entire assembly or nothing ---
    --- On body part severance: SeveranceService (Q65, S11) handles all cascading effects ---
    ---   SeveranceService detaches all worn items on severed part ---
    ---   (severance bypasses unequip-order — physical destruction overrides) ---
    ---   For Separable multi-coverage: parts below sever point detach with limb, ---
    ---   parts above sever point stay on body (Q39) ---
    ---   For Inseparable: severing rips the item — severed section detaches, ---
    ---   remainder stays but item is damaged (Q43) ---
    --- For Inseparable with missing parts: still equippable normally, just has ---
    ---   coverage gaps where destroyed parts were (Q53). ---

ContainerDestructionService                          ** UPDATED (Q1, Q2, Q11, Q28) **
    OnDestroyed(AssembledItem with container parts):
        1. Mark item LifecycleState.Destroyed
        2. Eject all compartment contents as PlacedObjects at item's world position
        3. Create scrap PlacedObject: category Debris, IsScrap = true,
           MaterialId = item's primary material, Mass = item mass * 0.5 (Q11)
        4. If nested, remove from parent (parent weight decreases by snapshot weight)
        5. Notify UI for refresh

ScrapProcessingRecipe                                ** NEW (Q11) **
    --- Auto-generated from scrap material, not manually defined per item ---
    Input: scrap PlacedObject (IsScrap = true)
    Output: raw material (MaterialId from scrap), weight = scrap weight * 0.9
    --- Total recovery chain: Container(10kg) -> Scrap(5kg) -> Material(4.5kg) = 55% ---

SpeciesDefinitionService                             ** NEW (S1), UPDATED (Q56, S6) **
    --- Loads and caches species definition data from JSON files ---
    --- One JSON file per species (Q49): species/{speciesId}.json ---
    SpeciesDefinition GetSpecies(string speciesId)
    --- Species definition contains: ---
    ---   Body part configurations (part types, hierarchy, counts) ---
    ---   OrganDefinition list (organ types, counts, vital flags, timers) ---
    ---   HandCount (Q12) ---
    ---   BodyPartWearCapability per body part type (Q48) ---
    ---   Initial equipment loadout definition (Q51) ---
    --- DataAccess layer loads JSON, Core layer consumes via interface ---
    --- Cached after first load per species ID ---
    --- VALIDATION (S6): On load, validates organ/body-part coherence: ---
    ---   All ParentBodyPartId references in organs must point to body parts ---
    ---   that exist in the same species definition. Catches data errors early. ---
    ---   Fails fast with descriptive error if an organ references a non-existent body part. ---
    --- NO SCHEMA VALIDATION (Q56): No JSON schema validation for species files at this time. ---
    ---   Only structural coherence (S6) is checked, not schema correctness. ---
```

**Creature storage model (UPDATED Q28, Q29, Q30, Q31):**
- Creature has `HandSlots` — count = `SpeciesDefinition.HandCount`, each holds one item (Q5, Q12)
- Species with 0 hands cannot hold anything and cannot pick up items (Q12)
- Creature's worn containers are tracked via `BodyPartComponent.WornItems` — a backpack is worn on the Torso
- Each container-capable part within a worn container is a separate Compartment (Q29)
- Each Compartment has independent volume + weight limits (Q30)
- **UI note (Q52):** When a container has only one compartment, suppress the compartment label in the UI. Only show compartment labels when there are multiple compartments.
- Total inventory = hand-held items + union of all compartments across all worn containers
- **No `InventoryDto` on the character (Q21).** All items are owned by compartments. Hand-held items tracked by `HandSlotDto`. There is no flat item list on the character.
- **No built-in pockets.** A creature with no containers and full hands cannot carry more items (Q5)
- Containers can nest (Q6): Chest -> Backpack -> Pouch. Hard limit 10 levels.
- **Cannot modify nested containers (Q15).** Must take a container out of its parent before adding/removing items. Weight snapshot at insertion.

**Equipment model (REPLACES EquipmentSlot enum):**
- Equipment is bound to actual body part instances, not abstract slots (Q32–Q35)
- Each BodyPartComponent knows what it's wearing via `List<WornItemEntry>` (Q32)
- Wear layers are limited by the **material type** of the equipped item, not by species or body part (Q55)
- Each body part has `MaxWearSlots` = 6 (standardised Q59). Each material consumes a FIXED number of slots based on its `MaterialCategoryGroup`: LightLayer=1, MediumLayer=2, HeavyLayer=3 (Q59). No "all remaining" concept.
- Equip-order constraint (S5): items must be equipped innermost-layer-first (light before medium before heavy). Cannot put cloth on top of metal.
- Multi-coverage items are assembled from parts, each covering a body part (Q35, Q39)
- Three equip modes: Individual, Separable, Inseparable (Q43)
- Inseparable armour with missing parts can still be equipped normally — it just has coverage gaps (Q53)
- Limb severance detaches worn items on severed parts (Q39)
- Worn item protection is material-based: cloth stops scratches, metal stops all (Q33)
- Worn items degrade from absorbed damage; at durability 0 they become scrap (Q33)
- **EquipmentSlot enum is retired.** Slots are derived from creature anatomy + species wear capabilities (Q48)
- **Monsters:** randomly generated armour sets from available materials and definitions, generated at dungeon generation time and stored per dungeon (Q51, Q60)
- **Players:** start with basic clothes defined per character in JSON files. Future: proper UI for character outfit creation (Q51)

### 3.5 Layer 5 — Placed Objects (lightweight proxies) ** RENAMED (Q24) **

> **RESOLVED (Q24):** "Floor" renamed to "Placed" throughout. `FloorObject` -> `PlacedObject`, `FloorLocationContext` -> `PlacedLocationContext`, `FloorObjectCategory` -> `PlacedObjectCategory`, `FloorPickupService` -> `PlacedPickupService`, `FloorExamineService` -> `PlacedExamineService`, `FloorObjectDetail` -> `PlacedObjectDetail`, `ScrapFloorObjectDto` -> `ScrapPlacedObjectDto`.

```
PlacedObject                                         ** RENAMED from FloorObject (Q24) **
    EntityId ObjectId
    PlacedObjectCategory Category (Material, BodyPart, Item, Container, Debris)
    PlacedLocationContext Location (Dungeon, Surface, Space, Interior)
    SpatialCoordinate Position
    int? DepthLevel, int? DungeonIndex (Dungeon-specific)
    double Mass, float VisualScale
    string DisplayName
    bool IsScrap = false                             ** NEW (Q11) **

> **RESOLVED (Q17):** Scrap items on the placed surface display a small red X overlay on their sprite if no dedicated scrap graphic exists. Long-term, proper scrap graphics will be created per material/item type.

> **RESOLVED (Q23):** Scrap items auto-cleanup after **1 game-day** (86400 game-seconds). A `ScrapCleanupService` periodically checks elapsed game time against each scrap item's creation timestamp and removes expired scrap. This prevents unbounded scrap accumulation from container destruction over long play sessions.

    --- Optional category-specific fields ---
    DefinitionId? MaterialId
    BodyPartType? PartType
    string? SpeciesId
    EntityId? LinkedItemId
    EntityId? LinkedContainerId (for placeable containers — chest, backpack on ground)
    bool IsDeferredContent = false                   ** NEW (Q42) **
    --- When true, this placed object has not been opened/interacted with yet ---
    --- On first interaction (open/examine), the system hydrates it: ---
    ---   generates random contents, resolves the full AssembledItem, etc. ---
    --- Used for dungeon-generated containers (backpacks, chests) (Q42) ---
    --- PERSISTENCE (Q50): Only save IsDeferredContent = true. Do NOT pre-generate contents. ---
    ---   Contents vary across loads — acceptable. Generated on first interaction. ---

PlacedExamineService                                 ** RENAMED (Q24), UPDATED (Q10, Q14, Q42) **
    PlacedObjectDetail Examine(PlacedObject)
    --- Returns a transient read-only detail view ---
    --- No turn/time cost to examine (Q14) ---
    --- Detail object is discarded after UI panel closes ---
    --- For deferred-content objects (Q42): examine triggers hydration ---
    ---   but does NOT generate contents until actually opened ---

PlacedObjectDetail (value object)                    ** RENAMED (Q24), UPDATED (Q14) **
    string FullName                                  (display name)
    double Weight                                    (mass in kg)
    string MaterialName                              (primary material)
    --- Minimal for now (Q14). Future: per-type expansion without interface change ---

> **RESOLVED (Q19):** Examine expansion is driven by specific feature requirements (e.g. appraisal skill, crafting inspection), not speculative. Each new feature adds properties to `PlacedObjectDetail` and a corresponding hydration path. No speculative fields.

DeferredContentGeneratorRegistry                     ** NEW (S4), UPDATED (Q57) **
    --- Registry pattern: container type -> content generator ---
    Register(string containerType, IDeferredContentGenerator generator)
    IDeferredContentGenerator GetGenerator(string containerType)
    --- PlacedExamineService delegates to this registry for IsDeferredContent hydration ---
    --- Each container type (dungeon chest, backpack, barrel, etc.) has its own ---
    ---   content generator registered at startup ---
    --- STARTUP REGISTRATION (Q57): All content generators register at application startup ---
    ---   (eager registration). Fails fast if a required generator is missing. ---
    ---   No lazy/on-demand registration — ensures all generators are available ---
    ---   before any dungeon interaction can occur. ---
    --- Generators produce randomised contents appropriate to the container type, ---
    ---   dungeon level, difficulty, and other context ---
    --- After generation, IsDeferredContent is set to false and contents persist normally ---
```

### 3.6 Layer 6 — Material Composition (deferred for MVP)

```
Phase 1 (now):  Keep single MaterialId per component. Purity-as-proxy for ores.
Phase 2 (later): Add MaterialComposition to PhysicalBase alongside MaterialId.
                  Existing code continues to work via MaterialId (primary material).
                  New systems can inspect full composition.

MaterialComposition
    MaterialLayer[] Layers (MaterialId + Proportion)
    DefinitionId PrimaryMaterialId => Layers[0].MaterialId
```

This is an additive change that doesn't break existing code.

### 3.7 Layer 7 — Game Time System (NEW, Q13)

```
GameTimeService                                      ** NEW (Q13) **
    --- Foundational cross-cutting service. Injected into any time-dependent system. ---
    double TotalGameSeconds                          (accumulated game time since world creation)
    double GameTimeMultiplier = 10.0                 (configurable — game runs 10x real time by default)
    double DeltaGameTime                             (last frame: realDelta * GameTimeMultiplier)
    bool IsPaused                                    (pauses game time progression)

    --- Time units ---
    1 game-second  = 1/10 real second  (at default 10x)
    1 game-minute  = 60 game-seconds
    1 game-hour    = 3600 game-seconds
    1 game-day     = 86400 game-seconds  = 8640 real seconds = 2.4 real hours (at 10x)
    1 game-month   = 30 game-days       = 2592000 game-seconds

    --- Helper methods ---
    double ToGameDays(double gameSeconds)
    double ToGameMonths(double gameSeconds)
    bool HasElapsed(double startGameSeconds, double durationGameDays)

    --- Persistence ---
    TotalGameSeconds must be saved and restored.
    GameTimeMultiplier is a setting, not persisted per save (global config).

> **RESOLVED (Q16):** Game time simply resumes from where it left off on save/load. No offline time accumulation. `TotalGameSeconds` is persisted in `SaveGameDocument` and restored on load.

GameTimeSettings                                     ** NEW (Q13) **
    double GameTimeMultiplier = 10.0                 (how many times faster than real time)
    --- Configurable in game settings UI ---
    --- Affects all time-dependent systems uniformly ---
```

**Systems that depend on GameTimeService:**
- `CorpseDecayService` — Fresh->Rotten at 3 game-days, Rotten->Skeleton at 60 game-days
- `ScrapCleanupService` — removes expired scrap after 1 game-day
- Future: food spoilage, plant growth, NPC schedules, weather cycles, etc.

### 3.9 Layer 9 — Combat Damage Pipeline ** NEW (G2, G3, G4, G5, G6, G7, Q33, Q36, Q44, Q45, R11–R15, R18, R20) **

> This layer describes the full damage resolution chain from attack to injury effects.
> It replaces the current inline `ApplyDamage` on CreatureEntity with a comprehensive pipeline
> that integrates armour, tissue depth, organs, and injury effects.

```
DamagePipelineService                                ** NEW (R20), UPDATED (S2, Q62, S9, Q67, Q73) **
    --- Orchestrates the full hit resolution chain ---
    --- PURE CALCULATION (Q62, S9): returns DamageReport only ---
    ---   Does NOT create scrap, update equipment, or fire events ---
    ---   All side effects handled by CombatOutcomeProcessor (S9) ---
    --- READS LIVE STATE DIRECTLY (Q67): pipeline reads current durability, ---
    ---   wound state, and worn items from live objects (read-only access). ---
    ---   No pre-snapshot needed. Single-threaded (Q64) prevents mid-pipeline ---
    ---   state changes. Simple and avoids memory cost. ---
    --- CONFIGURABLE STEP CHAIN (Q73): pipeline supports step configuration ---
    ---   to skip steps not relevant to a damage type. Non-combat damage ---
    ---   (fall, poison, lava) can reuse the same pipeline with steps like ---
    ---   HitLocation and ArmourResolution skipped. A future ---
    ---   EnvironmentalDamageService (S17) would call this pipeline with a ---
    ---   reduced step configuration. Default config runs all 9 steps. ---
    DamageReport ResolveDamage(CreatureEntity target, DamagePacket attack, PipelineStepConfig? config = null):

DamageReport (value object)                          ** NEW (S2), UPDATED (S7, Q58) **
    --- Captures all outcomes from the 9-step damage pipeline ---
    BodyPartComponent HitPart                        (which body part was hit)
    DamagePacket OriginalDamage                      (incoming damage before armour)
    double DamageAfterArmour                         (remaining after armour resolution)
    List<ArmourDamageEntry> ArmourDamage             (which armour parts took damage, durability changes)
    List<ArmourBreakEntry> ArmourBreaks              (which armour parts broke during this hit — S7)
    --- ArmourBreakEntry: ItemPartId, MaterialId, ScrapMass, BodyPartExposed (S7) ---
    --- Feeds combat log directly: "Your iron gauntlet shatters!" ---
    --- UI does not need to diff state — break events are explicit ---
    WoundSeverity WoundSeverity                      (resulting wound)
    PenetrationDepth PenetrationDepth                (how deep the wound went)
    List<OrganHitEntry> OrganHits                    (which organs were hit, if any)
    StatModifierSet InjuryEffects                    (stat changes from injuries)
    bool IsLethal                                    (did this hit cause death or start death timer)
    List<DeathTimer> DeathTimersStarted              (new death timers from this hit)
    --- Enables: combat log display, damage preview UI, unit testing of pipeline ---
    --- Returned by DamagePipelineService.ResolveDamage ---
    --- PERFORMANCE (Q58): Use object pooling for DamageReport to reduce allocation ---
    ---   pressure in large battles. Pool and reuse instances rather than allocating new ---
    ---   ones per hit. Reset all fields on acquire from pool. ---
    --- POOL IMPLEMENTATION (Q64): Simple Stack<DamageReport> — single-threaded. ---
    ---   No ConcurrentBag or thread-safe pool needed. Gameplay logic is single-threaded ---
    ---   for now. Can upgrade to concurrent pool if multi-threading is added later. ---

    --- Pipeline steps: ---
        1. HitLocationService.SelectHitTarget(target, zone)
           -> BodyPartComponent targetPart
        2. ArmourResolutionService.ResolveArmour(targetPart, attack)
           -> Iterates WornItems outermost layer first
           -> Each worn item's material hardness reduces damage
           -> Remaining damage degrades worn item's durability (calculated, not applied)
           -> If calculated durability reaches 0:
              REPORTS break via ArmourBreakEntry in DamageReport (Q62, S9)
              Does NOT create scrap or update equipment — pipeline is report-only
              body part layer noted as exposed in report
           -> Returns remaining damage after all armour
        3. WoundService.ApplyWound(targetPart, remainingDamage)
           -> Determines wound severity from damage vs part mass (existing)
           -> Escalation rules: scratch -> cut -> deep wound -> severed (existing)
        4. TissueDepthService.ResolvePenetration(targetPart, woundSeverity)  ** NEW **
           -> Uses tissue layers (Skin, Flesh, Bone) to determine penetration depth
           -> Weapon type affects penetration: spear > sword for piercing (Q44)
           -> At DeepWound or higher, checks for organ containment
        5. WoundDepthService.RollOrganHit(targetPart, penetrationDepth)  ** NEW (R18) **
           -> If targetPart contains organs (ParentBodyPartId -> ChildOrganIds)
           -> Probability roll: weapon type, penetration depth, organ size
           -> Returns which organ(s) were hit, or none
        6. If organ hit:
           OrganDamageService.ApplyOrganDamage(organ, damage)  ** NEW **
           -> Applies wound to organ body part
           -> Triggers organ-specific consequences via InjuryEffectService
        7. InjuryEffectService.ComputeEffects(creature)  ** NEW (R11, Q40) **
           -> Data-driven per species (Q40)
           -> Scans all body parts for wound state
           -> Aggregates stat modifiers:
              injured leg -> speed reduction
              injured arm -> accuracy/strength reduction
              lost ear -> awareness reduction
              injured eyes -> accuracy reduction (all eyes = near-blind)
              organ damage -> specific effects per organ definition
           -> Returns StatModifierSet applied to creature
        8. CriticalInjuryService.CheckDeathConditions(creature)  ** NEW (R12) **
           -> Head severed -> instant death
           -> Brain destroyed -> instant death
           -> Heart destroyed -> death timer (5 game-seconds, from OrganDefinition)
           -> All lungs destroyed -> death timer (30 game-seconds)
           -> Liver/Kidneys/Stomach destroyed -> lingering death (game-days)
           -> Multiple organ trauma -> cumulative timer
        9. BleedService.Update(creature, deltaTime) (existing, per-tick)
           -> Sums all active bleed rates from all body parts
           -> Drains blood volume
           -> Blood loss death if volume reaches 0

ArmourResolutionService                              ** NEW (G2, Q33), UPDATED (Q62, S9, Q67) **
    --- PURE CALCULATION (Q62, S9): does NOT modify state or create scrap ---
    --- READS LIVE STATE (Q67): reads current durability from worn items directly ---
    --- Calculates damage reduction and durability loss, reports results ---
    ResolveArmour(BodyPartComponent part, DamagePacket attack):
        For each WornItemEntry on part (outermost layer first):
            materialHardness = item part's material structural strength
            damageReduction = materialHardness-based formula
            remainingDamage -= damageReduction
            durabilityDamage = absorbed damage * degradation factor
            calculatedDurability = item.Durability - durabilityDamage
            Record ArmourDamageEntry(itemPartId, durabilityDamage)
            If calculatedDurability <= 0:
                Record ArmourBreakEntry(itemPartId, materialId, scrapMass, bodyPartExposed)
                --- Does NOT call EquipService.BreakArmourPart (Q62) ---
                --- Does NOT create scrap PlacedObject (Q62) ---
                --- Break event is data in the DamageReport for CombatOutcomeProcessor ---
                If Inseparable item: record remainder as damaged (Q43)
        Return remainingDamage + all ArmourDamageEntry + ArmourBreakEntry lists

    --- Protection by material type (Q33): ---
    --- Cloth: blocks Scratch only. Stops minor surface damage. ---
    --- Leather: blocks Scratch and Cut. Does not stop deep penetration. ---
    --- Metal: blocks all wound types (Scratch, Cut, DeepWound). ---
    ---   Only extreme/boss-level damage or weapon-specific abilities bypass metal. ---
    --- These thresholds are data-driven per material definition, not hard-coded. ---

CombatOutcomeProcessor                               ** NEW (Q62, S9), UPDATED (Q65, Q66, S11, S13, S14) **
    --- Consumes a DamageReport and performs all side effects ---
    --- Separation of concerns: DamagePipelineService calculates, this acts ---
    ProcessOutcome(CreatureEntity target, DamageReport report, CombatSource source):
        1. Apply armour durability changes:
           For each ArmourDamageEntry in report.ArmourDamage:
               Update actual item durability on the worn item
        2. Process armour breaks:
           For each ArmourBreakEntry in report.ArmourBreaks:
               EquipService.BreakArmourPart(creature, entry.ItemPartId)
               -> Removes item from body part's WornItems
               -> Creates scrap PlacedObject (entry.MaterialId, entry.ScrapMass)
               -> If Inseparable: remainder stays wearable with coverage gap (Q43)
        3. Apply wounds and injury effects:
           Update target's body part wound states from report
           Apply StatModifierSet from report.InjuryEffects
           --- SEVERANCE DELEGATION (Q65, S11, S14): ---
           If report.WoundSeverity = Severed:
               SeveranceReport sevReport = SeveranceService.ProcessSeverance(target, report.HitPart)
               --- SeveranceReport (S14) captured for UI event consolidation ---
               --- Severance outcomes included in batched UI events (Q66) ---
        4. Start death timers:
           For each DeathTimer in report.DeathTimersStarted:
               Register timer on creature
        5. Fire UI events (using CombatSource for attribution, S13):
           Combat log entries from DamageReport data + CombatSource attribution
               --- "The goblin hits you" vs "You step on a spike trap" ---
           Armour break notifications ("Your iron gauntlet shatters!")
           If severance occurred: severance-specific log entries from SeveranceReport
               --- "The goblin severs your left arm!" ---
               --- "Your gauntlet is destroyed in the severance" ---
           Health/status bar updates

    --- BATCH PROCESSING (Q66): ---
    ProcessBatch(CreatureEntity target, List<DamageReport> reports, CombatSource source):
        --- For multi-hit attacks that produce multiple DamageReports ---
        For each report in reports:
            Execute steps 1-4 from ProcessOutcome (all mutation)
            Collect any SeveranceReports from step 3
        Consolidate UI events (using CombatSource for attribution):
            --- Single batch of combat log entries instead of per-hit firing ---
            --- Summary entries: "The fireball hits 3 body parts..." ---
            --- All armour break notifications batched ---
            --- All severance outcomes batched ---
            --- Single health/status bar update at end ---
        Fire consolidated UI events

    --- This service owns ALL mutation and side effects from combat ---
    --- Delegates severance to SeveranceService to avoid becoming a god class (Q65, S11) ---
    --- DamagePipelineService is testable in isolation as pure calculation ---
    --- CombatOutcomeProcessor can be tested with mock DamageReports ---

CombatService                                        ** NEW (Q68, S12), UPDATED (Q70, Q71, Q74, Q77, S13, S15) **
    --- Thin orchestrator — single entry point for COMBAT damage resolution ---
    --- COMBAT ONLY (Q70): does NOT handle fall damage, poison, environmental hazards ---
    ---   Non-combat damage types (fall, poison, lava, drowning) are future scope ---
    ---   and will use the same DamagePipelineService with configurable step chain (Q73) ---
    ---   via a future EnvironmentalDamageService (S17) ---
    --- AI, player actions, and traps all call CombatService ---
    --- Owns the full flow: pipeline -> processor -> pool return ---

    --- Single-hit flow: ---
    ResolveCombat(CreatureEntity target, DamagePacket attack, CombatSource source):
        --- CombatSource (S13): identifies attacker for attribution ---
        ---   Enables: combat log ("The goblin hits you"), AI retaliation, ---
        ---   experience/kill tracking, UI presentation per source type ---
        DamageReport report = DamagePipelineService.ResolveDamage(target, attack)
        CombatOutcomeProcessor.ProcessOutcome(target, report, source)
        DamageReportPool.Return(report)

    --- Batch flow — multi-target (Q71): ---
    ResolveCombatBatch(List<CombatTarget> targets, CombatSource source):
        --- For AoE attacks hitting multiple creatures (e.g. fireball hitting 3 goblins) ---
        --- CombatTarget (S15): { CreatureEntity Target, AttackDefinition Attack, ---
        ---   BodyPartComponent? ForcedHitLocation }. Optional ForcedHitLocation for ---
        ---   aimed strikes (e.g. "attack the left arm"). ---
        ---   SPELL ATTACKS (Q80): spells use AttackDefinition like any other attack. ---
        ---   A spell has a chance to miss, so it flows through CombatTarget with ---
        ---   the spell's AttackDefinition. Spell damage is NOT a separate path. ---
        --- Multiple CombatTarget entries per creature = multiple attacks (Q74): ---
        ---   e.g. dual-wielding produces 2 CombatTargets for the same creature. ---
        ---   Each CombatTarget is one attack instance. ---
        For each target in targets:
            List<DamageReport> reports = target.Attacks.Select(a => DamagePipelineService.ResolveDamage(target.Creature, a))
            CombatOutcomeProcessor.ProcessBatch(target.Creature, reports, source)
            reports.ForEach(r => DamageReportPool.Return(r))
        --- Cross-target UI consolidation: "The fireball hits 3 enemies..." ---
        --- Single summary combat log entry for the entire AoE effect ---

    --- CombatSource (S13): enum or interface identifying the attacker ---
    ---   CreatureSource (attacker entity), TrapSource (trap entity), ---
    ---   EnvironmentalCombatSource (e.g. spike pit — still combat, not fall damage) ---
    ---   NOTE (Q78): Non-combat environmental damage uses EnvironmentalSource ---
    ---     (separate value object), not CombatSource. CombatSource is combat-only. ---
    ---   SELF-INFLICTED (Q77): CombatSource can represent self-inflicted combat ---
    ---   damage (e.g. reflected spell). When CombatSource.Attacker = target, ---
    ---   AI retaliation logic must check for self-target to prevent the creature ---
    ---   from retaliating against itself. XP attribution skipped for self-damage. ---
    ---   Enables: combat log attribution, AI retaliation targeting, ---
    ---   experience/kill attribution, different UI presentation per source type ---

    --- Manages DamageReport pool lifecycle (acquire inside pipeline, return after processing) ---
    --- Prevents callers from needing to know about pipeline/processor/pool details ---
    --- Clean abstraction: callers say "resolve this attack" and CombatService handles everything ---

SeveranceService                                     ** NEW (Q65, S11), UPDATED (Q69, Q72, Q75, Q76, S14, S16) **
    --- Handles ALL cascading effects when a body part is severed ---
    --- Called by CombatOutcomeProcessor when DamageReport.WoundSeverity = Severed ---
    --- Prevents CombatOutcomeProcessor from becoming a god class ---
    ProcessSeverance(CreatureEntity target, BodyPartComponent severedPart):
        1. Detach all worn items on severed part:
           --- Bypasses unequip-order (Q61) — physical destruction overrides layer ordering ---
           --- For Separable multi-coverage: parts below sever point detach with limb,
               parts above sever point stay on body (Q39) ---
           --- For Inseparable: severing rips the item — severed section detaches,
               remainder stays but item is damaged (Q43) ---
           --- SCRAP CONVERSION (Q75): worn armour on severed part is converted to ---
           ---   scrap objects using the same pattern as ContainerDestructionService: ---
           ---   same primary material, IsScrap flag, weight halved. The scrap items ---
           ---   remain on the severed limb PlacedObject. ---
           ---   SCRAP REPROCESSING (Q81): scrap from severance can be reprocessed ---
           ---   in the processing scene. Different materials may require different ---
           ---   processing methods. Same processing path as container scrap (R7). ---
           --- NON-ARMOUR SURVIVAL (S16): non-armour items (rings, amulets) that can ---
           ---   survive severance remain intact on the PlacedObject. ---
           ---   SeveranceReport separates WornItemsAsScrap from SurvivingItems. ---
        2. Destroy child organs of severed part:
           --- Cascades through ChildOrganIds on the severed BodyPartComponent ---
           --- Each destroyed organ triggers its own consequences (death timer, stat loss) ---
           --- e.g. severing head destroys brain -> instant death ---
        3. Apply bleed rate spike:
           --- Bleed rate is data-driven per species and body part type (Q72) ---
           --- Defined in species definition: SeveranceBleedRate per body part ---
           --- Larger limbs (leg) bleed more than smaller ones (finger) ---
           --- Species-specific: troll regeneration could reduce severance bleed ---
           --- ZERO RATE SKIP (Q76): if SeveranceBleedRate is 0 for this species/ ---
           ---   body part (e.g. golem's stone arm), skip bleed entirely. ---
           ---   SeveranceReport.BleedRateApplied = 0. No bleed spike created. ---
           --- Immediate and sustained bleed from open wound (when rate > 0) ---
        4. Convert severed limb to PlacedObject:
           --- Severed body part becomes a SINGLE PlacedObject (Q69) ---
           --- Category: BodyPart, limb and attached worn items stay together ---
           --- Worn armour on the limb is effectively scrap — damaged beyond use ---
           --- Player picks up the limb as one object; worn items are scrap on it ---
           --- Can be examined, picked up (if hands available) ---
    --- Returns SeveranceReport value object (S14) — see below ---
    --- Complex cascade logic is isolated here, not spread across CombatOutcomeProcessor ---
    --- Testable independently with mock creature + body part data ---

SeveranceReport (value object)                       ** NEW (S14), UPDATED (Q75, S16) **
    --- Captures all outcomes from SeveranceService.ProcessSeverance ---
    --- Returned to CombatOutcomeProcessor so it can include severance ---
    ---   outcomes in the UI event batch (Q66) ---
    --- Keeps "mutation returns data, caller fires events" pattern consistent ---
    BodyPartComponent SeveredPart                    (which body part was severed)
    List<OrganDestroyedEntry> OrgansDestroyed        (which organs cascaded, consequences)
    List<ScrapEntry> WornItemsAsScrap                (armour items converted to scrap — S16)
    --- ScrapEntry: same pattern as ContainerDestructionService scrap (Q75) ---
    --- MaterialId, ScrapMass (original mass * 0.5), IsScrap = true ---
    List<WornItemSurvivedEntry> SurvivingItems       (non-armour items that survived — S16)
    --- e.g. rings, amulets — remain intact on the PlacedObject ---
    --- CombatOutcomeProcessor routes scrap to ScrapCleanupService ---
    ---   and surviving items remain on the PlacedObject contents ---
    double BleedRateApplied                          (magnitude of bleed spike, 0 if skipped Q76)
    PlacedObject CreatedPlacedObject                 (the severed limb on the floor)

CombatTarget (value object)                          ** NEW (S15) **
    --- Lightweight value object used by CombatService.ResolveCombatBatch (Q71) ---
    --- One CombatTarget = one attack instance against one creature ---
    --- Multiple entries per creature = multiple attacks (Q74, e.g. dual-wielding) ---
    CreatureEntity Target                            (the creature being attacked)
    AttackDefinition Attack                          (the attack being applied)
    BodyPartComponent? ForcedHitLocation             (optional aimed strike — S15)
    --- ForcedHitLocation overrides HitLocationService random selection ---
    ---   Enables targeted attacking: "attack the left arm" ---
    ---   When null, HitLocationService selects randomly as normal ---
    ---   AIMED STRIKE PENALTY (Q79, Q84): aimed strikes carry a configurable ---
    ---   accuracy penalty per body part. Penalty data lives on the ---
    ---   BodyPartComponent definition itself (Q84) — each body part type ---
    ---   declares its aimed-strike difficulty (AimedStrikePenalty field). ---
    ---   Smaller/harder-to-reach parts (Head) have higher penalty than ---
    ---   larger targets (Torso). Loaded from species definitions. ---
    ---   Penalty applied as a modifier in the hit-chance calculation. ---
    ---   SPELL ATTACKS (Q80): spells use CombatTarget with the spell's ---
    ---   AttackDefinition. Spells can miss. No separate damage path. ---

EnvironmentalDamageService                           ** NEW (S17), UPDATED (Q78, Q83) — PLACEHOLDER **
    --- Future service for non-combat damage: fall, poison, lava, drowning ---
    --- Reserved to prevent CombatService scope creep (Q70) ---
    --- Calls DamagePipelineService with reduced PipelineStepConfig (Q73): ---
    ---   Typically skips HitLocation (damage applied to specified body part) ---
    ---   Typically skips ArmourResolution (fall damage bypasses armour) ---
    ---   Remaining steps (wound, tissue, organ, injury, critical, bleed) run normally ---
    --- TWO METHODS (Q83): ---
    ---   ApplyInstantDamage(target, damagePacket, targetPart, EnvironmentalSource) ---
    ---     For one-shot damage: fall damage, spike trap, single lava tick ---
    ---   ApplyOverTimeDamage(target, damagePacket, targetPart, EnvironmentalSource, tickRate) ---
    ---     For sustained damage: poison, lava immersion, drowning ---
    ---     Manages tick scheduling — each tick calls DamagePipelineService ---
    ---     tickRate = GameSeconds between applications ---
    --- ENVIRONMENTAL SOURCE (Q78): uses EnvironmentalSource value object ---
    ---   (not CombatSource) to identify the damage origin for death log / UI ---
    --- NOT IMPLEMENTED — interface and concept reserved for future scope ---

EnvironmentalSource (value object)                   ** NEW (Q78) **
    --- Identifies the origin of non-combat environmental damage ---
    --- Separate from CombatSource — avoids making CombatSource misleading ---
    ---   for non-combat contexts ---
    string DamageTypeName                             (e.g. "Lava", "Fall", "Poison", "Drowning")
    string? SourceDescription                         (optional — e.g. "the pit trap on level 3")
    --- Used by death log: "You were killed by Lava" ---
    --- Used by UI: damage source label in combat/event log ---
    --- No attacker entity — environment is the source ---
    --- XP attribution: no XP awarded for environmental deaths ---
    --- CAUSE-OF-DEATH PERSISTENCE (Q85): on creature death, the killing ---
    ---   EnvironmentalSource (or CombatSource for combat deaths) is ---
    ---   persisted as cause of death. Enables death screen, obituary, ---
    ---   and post-mortem review. Stored on creature's death state data. ---

PipelineStepConfig (value object)                    ** NEW (Q73) **
    --- Configures which steps DamagePipelineService executes ---
    --- Default: all 9 steps enabled (combat damage) ---
    --- Reduced configs for non-combat damage skip irrelevant steps ---
    bool SkipHitLocation                             (default false — skip for targeted/environmental)
    bool SkipArmourResolution                        (default false — skip for fall/poison)
    BodyPartComponent? TargetPart                    (explicit target when HitLocation skipped)
    --- Future: additional step skip flags as damage types expand ---
    --- Static factory: PipelineStepConfig.CombatDefault (all enabled) ---
    --- Static factory: PipelineStepConfig.Environmental(targetPart) ---

TissueDepthService                                   ** NEW (G3) **
    ResolvePenetration(BodyPartComponent part, WoundSeverity severity, WeaponType weaponType):
        --- Uses tissue layers from BodyPartComponent.Tissues ---
        --- Skin: outermost, low hardness ---
        --- Flesh: middle, low hardness ---
        --- Bone: innermost structural, high hardness ---
        --- Weapon type modifier (Q44): ---
        ---   Piercing (spear, arrow): high penetration bonus ---
        ---   Slashing (sword): moderate penetration ---
        ---   Blunt (mace): low penetration but high fracture chance ---
        --- Returns: PenetrationDepth (surface, flesh, bone, organ-reach) ---

WoundDepthService                                    ** NEW (R18, Q36, Q44) **
    RollOrganHit(BodyPartComponent externalPart, PenetrationDepth depth):
        If depth < organ-reach: return None
        Get ChildOrganIds from externalPart
        For each contained organ:
            hitChance = base chance * organ size factor * weapon penetration bonus
            --- Spear to head has higher brain-hit chance than sword (Q44) ---
            --- Larger organs (heart) easier to hit than small ones (kidney) ---
            If random roll < hitChance: return organ
        Return None

InjuryEffectService                                  ** NEW (R11, G4, Q40) **
    StatModifierSet ComputeEffects(CreatureEntity creature):
        --- Data-driven per species (Q40) ---
        --- Loads InjuryEffectDefinition for creature's SpeciesId ---
        --- Scans all body parts and their wound states ---
        --- Aggregates modifiers: ---
        ---   SpeedMultiplier, StrengthMultiplier, AccuracyMultiplier ---
        ---   AwarenessMultiplier, AttackSpeedMultiplier ---
        --- Cumulative: both legs injured = worse than one ---
        --- Severity scaling: scratch = minor, deep wound = major ---
        --- Special cases: all eyes lost = near-blind (0.1x accuracy) ---
        --- Death effects delegated to CriticalInjuryService ---

InjuryEffectDefinition (data file, per species)      ** NEW (Q40) **
    SpeciesId
    List<BodyPartInjuryEffect>:
        BodyPartType PartType
        WoundSeverity MinSeverity                    (threshold to trigger effect)
        string AffectedStat                          (Speed, Strength, Accuracy, etc.)
        double Multiplier                            (e.g. 0.7 = 30% reduction)
        bool Cumulative                              (true = stacks across multiple parts)
        string? SpecialEffect                        (e.g. "DropHeldItem", "CannotWalk")
    --- Example entries: ---
    --- { UpperLeg, Cut, Speed, 0.8, true }       -> each injured upper leg = 20% speed loss ---
    --- { Eye, Severed, Accuracy, 0.5, true }     -> each lost eye = 50% accuracy loss ---
    --- { Brain, DeepWound, "InstantDeath" }      -> brain damage = instant death ---
    --- { Heart, Severed, "DeathTimer:5" }        -> heart destroyed = 5s death timer ---

CriticalInjuryService                                ** NEW (R12, G5) **
    CheckDeathConditions(CreatureEntity creature):
        --- Head severed -> instant death ---
        --- Brain DeepWound or Severed -> instant death ---
        --- Heart destroyed -> death timer from OrganDefinition.DeathTimerSeconds ---
        --- All lungs destroyed -> death timer ---
        --- Vital organ damage -> death timer or instant based on IsVital + DeathTimerSeconds ---
        --- Multiple organ damage -> cumulative effect ---
        --- Sets creature.IsDead or starts DeathTimer on creature ---

DeathTimer                                           ** NEW (G5) **
    double RemainingGameSeconds                      (countdown to death)
    string Cause                                     (e.g. "Heart failure", "Lung collapse")
    --- Updated per tick by GameTimeService ---
    --- When reaches 0: creature dies ---
    --- DEFERRED (Q54): Healing/magic intervention to pause/remove timers is FUTURE SCOPE ---
    --- For now, death timers run to completion once started. No healing system yet. ---
```

**Existing services that remain but integrate into the pipeline:**
- `HitLocationService` — unchanged, selects body part weighted by volume/zone
- `WoundService` — unchanged core logic, but called by DamagePipelineService instead of inline
- `BleedService` — unchanged, runs per-tick as before
- `BloodState` — unchanged, tracks blood volume/ratio/type

**Changes to existing `CreatureEntity.ApplyDamage`:**
The current inline `ApplyDamage` method delegates to `DamagePipelineService.ResolveDamage`. This keeps the same external interface while routing through the full pipeline internally.

### 3.8 Layer 8 — Persistence Architecture (Gap Analysis)

> This section reviews how the proposed object hierarchy maps to the existing JSON-based persistence layer
> (`DesktopStorageClient`, `SaveGameDocument`, DTOs) and identifies gaps, inconsistencies, and required changes.

**Current Persistence Structure (pre-rethink):**

```
AppData/RandomDungeonFighter/
    characters.json         -> CharactersDocument (list of CharacterDto)
    items.json              -> ItemsDocument (list of ItemDto)
    settings.json           -> GameSettings
    dungeon_presets.json    -> DungeonPresetsDocument
    savegame.json           -> SaveGameDocument (session state)
```

**Target Persistence Structure (post-rethink, Q22, Q49):**

```
AppData/RandomDungeonFighter/
    characters.json         -> CharactersDocument (list of CharacterDto — no InventoryDto, Q21)
    items.json              -> ItemsDocument (list of ItemDto — with container fields, IsScrap, Q20)
    settings.json           -> GameSettings (+ GameTimeMultiplier, CanCorpsesRot, decay fields, P11)
    dungeon_presets.json    -> DungeonPresetsDocument
    species/                -> One JSON file per species (Q49, S1)
        humanoid.json       -> SpeciesDefinition (body parts, organs, wear capabilities, loadouts)
        spider.json         -> SpeciesDefinition
        {speciesId}.json    -> SpeciesDefinition
    savegame-session.json   -> SessionDocument (CharacterId, config, TotalGameSeconds, PlayerPosition)
    savegame-world.json     -> WorldDocument (CelestialBodyStates with all entity lists)
```

> **RESOLVED (Q49, S1):** Species definitions are stored as **one JSON file per species** in a `species/` subfolder. Each file contains the full `SpeciesDefinition`: body part configurations, organ definitions, hand count, wear capabilities, and initial equipment loadouts. Loaded and cached by `SpeciesDefinitionService` (S1). This is read-only reference data, not per-save state.

> **RESOLVED (Q50):** For deferred-content containers (dungeon chests, etc.), only `IsDeferredContent = true` is persisted. Contents are NOT pre-generated at save time. The hero has no idea what is inside an unopened container, and contents may vary across loads — this is acceptable. Contents are generated on first interaction and then persisted normally.

> **RESOLVED (Q22):** Save file will be **split** into separate files: `savegame-session.json` (player position, config, TotalGameSeconds, active character ID) and `savegame-world.json` (CelestialBodyStates with all entity lists). `DesktopStorageClient` gains new SemaphoreSlim gates for each file.

> **RESOLVED (Q20, Q24):** Container scrap uses `ScrapPlacedObjectDto` (renamed from ScrapFloorObjectDto, Q24) in a new `List<ScrapPlacedObjectDto> ScrapItems` on `CelestialBodyStateDto`. Contains: position, MaterialId, Mass, GameSecondsCreated (for Q23 cleanup timer). With FurnitureEntity eliminated (Q28), ALL container scrap comes from AssembledItem destruction and saves as `ItemDto` with `IsScrap = true`. `ScrapPlacedObjectDto` reserved for non-item debris only.

> **RESOLVED (Q21):** `InventoryDto` is removed entirely from `CharacterDto`. All items live in container DTOs (`ContainedItemIds`). Hand-held items are tracked by `HandSlotDto`. Materials and ResourceChunks need a new home — either as proper items or as fields on a processing-related container.

**Current SaveGameDocument Contents (will be split per Q22):**
```
SaveGameDocument (current — to be split into session + world)
    CharacterId, SessionConfigJson, MinRadius, MaxRadius
    SpatialManagerDto (region tree, seed)
    PlayerPositionDto (segment + local offset)
    Dictionary<string, CelestialBodyStateDto> (per-celestial-body state)

CelestialBodyStateDto (current)
    VoxelGeometryDto, VoxelStructureDto, VoxelMetadataDto
    BodyMaterialProfileDto
    List<MonsterInstanceDto>       -- living monsters (+ dead with IsDead, post-P1)
    List<CorpseEntityDto>          -- TO BE REMOVED (P1)
    List<DroppedItemEntityDto>     -- items on floor (reference by ItemId)
    List<DoorInstanceDto>
    List<DoorLevelConfigDto>
    List<ResourceChunkEntityDto>   -- resource chunks on ground
    --- NEW (post-rethink) ---
    List<ScrapPlacedObjectDto>     -- NEW (Q20, Q24): non-item scrap with GameSecondsCreated
    --- REMOVED (Q28) ---
    ~~List<FurnitureEntityDto>~~   -- ELIMINATED: furniture saves as ItemDto with IsPlaceable in items.json
```

> **UPDATE (Q28):** `FurnitureEntityDto` is eliminated. Placed furniture is an `AssembledItem` and saves as `ItemDto` with `IsPlaceable = true` in `items.json`. Position tracked via `DroppedItemEntityDto`. No separate furniture list needed in `CelestialBodyStateDto`.

**Current DTO Inventory (with post-rethink annotations — updated Q24-Q48):**
- `CharacterDto` — full character with body parts, blood, ~~inventory~~, equipment, stats. **Loses `InventoryDto` (Q21). Gains `HandSlotDto[]` (P3). `EquipmentDto` restructured (see below).**
- ~~`InventoryDto`~~ — **TO BE REMOVED (Q21).** Flat list of ItemIds + MaterialStacks + ResourceChunks. Items move to container DTOs.
- ~~`EquipmentDto` (current)~~ — **TO BE RETIRED (Q32, G7).** `Dict<string, string>` (slot name -> item ID). Replaced by body-part-based equipment. See new `WornItemEntryDto`.
- `ItemDto` — item with parts, connections, tags, lifecycle state. **Gains: nullable container/compartment fields, `IsScrap`, `GameSecondsCreated`, `IsPlaceable`, `IsWearable`, `EquipMode`, `ArmourCoverage[]` (P5, P6, Q25, Q28, Q33, Q43).**
- `PartDto` — individual item part with material, MQ/AQ, dimensions, transform, durability. **Gains: nullable `CompartmentDto` for container-capable parts (Q26).**
- `MonsterInstanceDto` — full monster with position, stats, body parts, blood. **Gains: death/decay fields (P1, P9). `HandSlotDto[]` (P3).**
- ~~`CorpseEntityDto`~~ — **TO BE REMOVED (P1).** Dead creatures stay as `MonsterInstanceDto` with `IsDead`.
- `DroppedItemEntityDto` — position + linked ItemId. **May gain `GameSecondsDropped` for scrap cleanup (P13). Also used for placed furniture position (Q28).**
- `ResourceChunkEntityDto` — position + dimensions + material + purity/yield
- `BodyPartDto` — body part state (wound severity, bleed rate, material, dimensions). **Gains: `List<WornItemEntryDto> WornItems` (Q32), `string? ParentBodyPartId` (Q36), `List<string>? ChildOrganIds` (Q36), organ health/death-timer fields (Q45, R13).**
- ~~**NEW:** `FurnitureEntityDto`~~ — **ELIMINATED (Q28).** Furniture saves as `ItemDto` with `IsPlaceable = true`. Position via `DroppedItemEntityDto`.
- **NEW:** `ScrapPlacedObjectDto` — position, MaterialId, Mass, GameSecondsCreated (Q20, Q24). Renamed from ScrapFloorObjectDto.
- **NEW:** `HandSlotDto` — SlotIndex, EquippedItemId, HeldItemId (P3)
- **NEW:** `WornItemEntryDto` — ItemId, LayerIndex, MaterialCategory (Q32). Replaces EquipmentDto for body-part equipment.
- **NEW:** `CompartmentDto` — MaxVolume, MaxWeight, CurrentVolume, CurrentWeight, List<string> ContentIds, AccessSpeed, IsDetachable (Q26, Q29, Q30). Nested in PartDto.
- **NEW:** `ArmourPartCoverageDto` — BodyPartId, CoveragePercent, ThicknessAtPart, CurrentDurability, MaxDurability (Q33, Q39, R15). Nested in ItemDto.
- **NEW:** `DeathTimerDto` — OrganType, RemainingGameSeconds, IsPaused (R13). Nested in MonsterInstanceDto for creatures with active death timers.

---

#### Persistence Gap Analysis

| # | Gap | Current State | Required State | Severity | Notes |
|---|-----|--------------|----------------|----------|-------|
| P1 | **Corpse merged into creature** | Corpses stored as `CorpseEntityDto` in a separate `Corpses` list. | Dead monsters stay in `Monsters` list with `IsDead = true`, `DeathState` fields. `CorpseEntityDto` eliminated entirely. | **High** | `MonsterInstanceDto` needs `DeathState` fields: `GameSecondsSinceDeath`, `DecayStage`, `FacingAngleAtDeath`, `BloodColorPacked`. The separate `Corpses` list is removed. |
| P2 | **GameTimeService state** | No game time in `SaveGameDocument`. | `SaveGameDocument` gains `double TotalGameSeconds`. | **Medium** | Simple addition. Restored on load (Q16). `GameTimeMultiplier` lives in `GameSettings`, not per-save. |
| P3 | **Hand slots** | No `HandSlot` concept in DTOs. `EquipmentDto` is a flat `Dict<string, string>`. | `CharacterDto` needs `List<HandSlotDto>` (SlotIndex, EquippedItemId, HeldItemId). `MonsterInstanceDto` needs the same. | **Medium** | Species with 0 hands have an empty list. Current `EquipmentDto.Slots` remains for non-hand equipment (armour, back, belt). |
| P4 | **Container contents** | Items belong to characters via flat `InventoryDto.ItemIds`. No container-item relationship. | **`InventoryDto` removed entirely (Q21).** All items live in container DTOs via `ContainedItemIds`. Hand-held items tracked by `HandSlotDto`. No flat item list on character. | **High** | `CharacterDto.Inventory` is eliminated. The relationship is: Character -> Equipment -> WearableContainer -> ContainedItemIds, and Character -> HandSlotDto -> EquippedItemId/HeldItemId. Materials and ResourceChunks need a new home (TBD). |
| P5 | **WearableContainer as Item** | `ItemDto` has no container fields (MaxVolume, MaxWeight, AccessSpeed, ContainedItemIds). | `ItemDto` gains optional container fields: `double? MaxVolume`, `double? MaxWeight`, `float? AccessSpeed`, `List<string>? ContainedItemIds`. Null = not a container. | **High** | Container items are still `ItemDto` instances — they just have additional nullable container fields. This avoids a separate DTO type and keeps the items.json structure unified. |
| P6 | **IsScrap flag** | `ItemDto` has no `IsScrap` field. `DroppedItemEntityDto` has no `IsScrap` field. | **Resolved (Q20, Q28):** `ItemDto` gains `bool IsScrap` for ALL container scrap (FurnitureEntity eliminated, all containers are AssembledItems). `ScrapPlacedObjectDto` (renamed Q24) reserved for non-item debris. Both include `GameSecondsCreated` for Q23 cleanup. | **Medium** | With Q28 unification, the two-path scrap model simplifies: all container scrap = `ItemDto.IsScrap` + `DroppedItemEntityDto` for floor position. |
| P7 | **PlacedObject persistence** | Floor items stored as `DroppedItemEntityDto` (position + ItemId). Resource chunks as `ResourceChunkEntityDto`. Corpses as `CorpseEntityDto`. No unified DTO. | **Confirmed (R8, Q24):** Keep split persistence. Each type saved in its own list: `DroppedItemEntityDto` for items (including placed furniture Q28), `ResourceChunkEntityDto` for chunks, dead creatures in `Monsters` list, `ScrapPlacedObjectDto` for non-item debris (Q20, Q24). `PlacedObject` is runtime proxy reconstituted at load. | **Low** | Everything on the floor IS saved — just in typed lists, not a monolithic `PlacedObjectDto`. At load, `PlacedObject` proxies are built by scanning all world-positioned entity lists. |
| P8 | **Furniture persistence** | No furniture in persistence. | **UPDATED (Q28):** `FurnitureEntityDto` eliminated. Placed furniture is an AssembledItem saved as `ItemDto` with `IsPlaceable = true` in `items.json`. Position via `DroppedItemEntityDto`. Container fields (Compartments, ContainedItemIds) on `ItemDto`/`PartDto`. `ScrapPlacedObjectDto` list kept for non-item debris. | **Low** | Simplified from original P8. No new DTO needed for furniture — it is just an ItemDto with flags. |
| P9 | **Decay stage in dead creatures** | `CorpseEntityDto.Age` is a float (seconds). No decay stage. | Dead `MonsterInstanceDto` gains `int DecayStage` (0=Fresh, 1=Rotten, 2=Skeleton) and `double GameSecondsSinceDeath`. The old `Age`/`MaxAge` fields are eliminated. | **Medium** | Decay stage is an enum stored as int. `GameSecondsSinceDeath` replaces the real-time `Age` field. `CorpseDecayService` computes stage from elapsed game time on load. |
| P10 | **EquipmentDto restructure** | `EquipmentDto.Slots` is `Dict<string, string>` (generic slot -> item ID). | **UPDATED (Q32, Q48, G7):** `EquipmentDto` is retired entirely. Equipment is now per-body-part: `BodyPartDto` gains `List<WornItemEntryDto> WornItems`. Each `WornItemEntryDto` has: `ItemId`, `LayerIndex`, `MaterialCategory`. Hand slots use separate `HandSlotDto[]`. | **High** | Major change from original P10. No longer keeping `EquipmentDto` for non-hand equipment. ALL equipment (armour, accessories, rings) binds to body parts via `WornItemEntryDto`. Data-driven `BodyPartWearCapability` per species defines what can be worn where. |
| P11 | **GameSettings expansion** | `GameSettings` has display/audio settings only. No game-logic settings. | `GameSettings` needs: `double GameTimeMultiplier`, `bool CanCorpsesRot`, `double FreshToRottenGameDays`, `double RottenToSkeletonGameDays`. | **Low** | Simple property additions with defaults. These are global config, not per-save. |
| P12 | **Container nesting in persistence** | No nesting concept. | A container's `ContainedItemIds` can include IDs of other container items. On load, the nesting tree is rebuilt by traversing `ContainedItemIds` recursively. No explicit nesting depth stored (it is computed). | **Low** | The Q15 no-modify-while-nested rule is a runtime constraint, not a persistence concern. Persistence just stores which items are in which containers. The nesting structure is implicit in the data. |
| P13 | **Scrap auto-cleanup** | No cleanup mechanism. Scrap would persist indefinitely. | **Resolved (Q23):** `ScrapCleanupService` removes scrap after 1 game-day. `ScrapFloorObjectDto` stores `GameSecondsCreated`. Wearable scrap (`ItemDto.IsScrap`) needs `GameSecondsCreated` on `ItemDto` or `DroppedItemEntityDto.GameSecondsDropped`. | **Medium** | New service + timestamp field. Runs periodically, compares `GameTimeService.TotalGameSeconds - GameSecondsCreated > 86400`. Prevents unbounded scrap accumulation. |
| P14 | **Split save files** | Single `savegame.json` for all session + world state. | **Resolved (Q22):** Split into `savegame-session.json` (player position, config, TotalGameSeconds, CharacterId) and `savegame-world.json` (CelestialBodyStates with all entity lists). | **Medium** | `DesktopStorageClient` gains new SemaphoreSlim gates. Need atomic save pattern (write-then-rename or sequential write with validation). Load reconstructs from both files. |
| P15 | **Organ persistence** | `BodyPartDto` has no organ fields. No parent-child body part relationships. | `BodyPartDto` gains: `string? ParentBodyPartId`, `List<string>? ChildOrganIds`, `float? OrganHealth`, `string? OrganType`. Organs are stored as additional entries in the body parts list with `ParentBodyPartId` linking to containing body part. | **Medium** | Organs are body parts, so they use existing `BodyPartDto` with additional nullable fields. `OrganDefinition` is loaded from species data at runtime, not persisted per-save. |
| P16 | **Body-part equipment persistence** | Equipment stored as `EquipmentDto.Slots` dictionary. No per-body-part worn items. | `BodyPartDto` gains `List<WornItemEntryDto>? WornItems`. Each `WornItemEntryDto`: `string ItemId`, `int LayerIndex`, `string MaterialCategory`. `EquipmentDto` retired. | **High** | Fundamental change to how equipment is persisted. Every equipped item is now tied to a specific body part instance via its `WornItems` list. |
| P17 | **Compartment persistence** | `ItemDto`/`PartDto` have no compartment fields. | `PartDto` gains optional `CompartmentDto?` for container-capable parts. `CompartmentDto`: `double MaxVolume`, `double MaxWeight`, `double CurrentVolume`, `double CurrentWeight`, `float AccessSpeed`, `bool IsDetachable`, `List<string> ContentIds`. | **Medium** | Multi-compartment containers have one `CompartmentDto` per container-capable `PartDto`. Total container capacity = sum of compartments. |
| P18 | **Armour coverage persistence** | No armour coverage data. | `ItemDto` gains optional `List<ArmourPartCoverageDto>?`. Each entry: `string BodyPartId`, `float CoveragePercent`, `float ThicknessAtPart`, `float CurrentDurability`, `float MaxDurability`. | **Medium** | Armour coverage is per-item, stored with the item. Links to body parts by ID for damage resolution. |
| P19 | **Death timer persistence** | No death timer concept. | `MonsterInstanceDto` gains optional `List<DeathTimerDto>?` for creatures with active death timers. Each `DeathTimerDto`: `string OrganType`, `double RemainingGameSeconds`, `bool IsPaused`. | **Low** | Only present on creatures with destroyed vital organs. Empty/null for healthy creatures. |

---

#### Persistence Consistency Check

| Aspect | Consistent? | Issue (if any) |
|--------|-------------|----------------|
| **Clean break (Q7)** | YES | All changes assume fresh DTOs. No migration code needed. |
| **GameTimeService (Q13, Q16)** | YES after P2 fix | `TotalGameSeconds` added to `SaveGameDocument` (in `savegame-session.json` per Q22). Multiplier in `GameSettings`. Resume on load. |
| **Corpse = dead creature (Q9)** | YES after P1+P9 fix | `MonsterInstanceDto` gains death/decay fields. `CorpseEntityDto` removed. Dead creatures persist in the `Monsters` list. |
| **Container system (Q1, Q15)** | YES after P4+P5+P17 fix | `InventoryDto` removed (Q21). Items owned by containers via `CompartmentDto.ContentIds`. Hand-held items via `HandSlotDto`. Nesting implicit. |
| **Hand slots (Q5, Q12)** | YES after P3+P10 fix | `HandSlotDto` per hand. Count matches `SpeciesDefinition`. |
| **Scrap (Q11, Q20, Q28)** | YES after P6+P13 fix | ALL container scrap saves as `ItemDto.IsScrap` in `items.json` (FurnitureEntity eliminated Q28). `ScrapPlacedObjectDto` reserved for non-item debris. Both include `GameSecondsCreated` for cleanup (Q23). |
| **Scrap cleanup (Q23)** | YES after P13 | `ScrapCleanupService` removes scrap after 1 game-day. Timestamps on scrap items. |
| **PlacedObject unification (Q24)** | YES (P7, R8) | Runtime proxy, not persistence concept. All placed entities saved in typed lists. Confirmed (R8). Renamed from FloorObject. |
| **Examine (Q10, Q14, Q19, Q42)** | YES | Examine is read-only runtime hydration. `IsDeferredContent` for lazy hydration. No persistence impact (deferred flag persisted on `ItemDto`). |
| **Scrap visual (Q17)** | YES | Renderer-only concern. `IsScrap` flag is persisted, rendering overlay is runtime. |
| **Zero-hand species (Q18)** | YES | `HandSlots` list is empty for zero-hand species. No persistence issue. |
| **InventoryDto removal (Q21)** | YES after P4 fix | `CharacterDto.Inventory` eliminated. Items tracked by containers + hand slots. Materials/ResourceChunks need new home (TBD). |
| **Split save files (Q22)** | YES after P14 | Session data in `savegame-session.json`, world state in `savegame-world.json`. Atomic save pattern needed. |
| **FurnitureEntity elimination (Q28)** | YES after P8 update | `FurnitureEntityDto` eliminated. Placed furniture saves as `ItemDto` with `IsPlaceable = true`. Position via `DroppedItemEntityDto`. |
| **Body-part equipment (Q32, Q48)** | YES after P10+P16 fix | `EquipmentDto` retired. Equipment persisted as `WornItemEntryDto` on `BodyPartDto`. Data-driven capabilities loaded from species data at runtime. |
| **Multi-compartment containers (Q26)** | YES after P17 | `CompartmentDto` on `PartDto` for container-capable parts. Per-compartment volume/weight/contents. |
| **Armour coverage (Q33, Q39)** | YES after P18 | `ArmourPartCoverageDto` on `ItemDto` for armour items. Per-part durability tracked for degradation. |
| **Organ system (Q36, Q45)** | YES after P15 | Organs as `BodyPartDto` with `ParentBodyPartId`. `OrganDefinition` loaded from species data. Health/death-timer fields on organ body parts. |
| **Death timers (R13)** | YES after P19 | `DeathTimerDto` on `MonsterInstanceDto`. Only present when vital organs destroyed. |

---

#### Persistence Architecture Recommendations

**R8 — Keep Split Persistence, Not Unified PlacedObjectDto:** ✅ CONFIRMED
The proposed `PlacedObject` (renamed from FloorObject, Q24) is a runtime proxy. In persistence, keep the current pattern:
- Items in `items.json` (referenced by ID from `DroppedItemEntityDto` which stores position)
- Resource chunks inline in `CelestialBodyStateDto`
- Dead creatures as `MonsterInstanceDto` with `IsDead = true` in the `Monsters` list
- Placed furniture as `ItemDto` with `IsPlaceable = true` in `items.json` (Q28 — FurnitureEntityDto eliminated)
- Non-item debris as `ScrapPlacedObjectDto` in `CelestialBodyStateDto.ScrapItems` (Q20, Q24)
The `PlacedObject` is reconstituted at load time by scanning all these sources for world-positioned entities.
**Clarification:** Everything on the floor IS saved — each type in its own typed list. The "split" means no monolithic `PlacedObjectDto`.

**R9 — Container-Item Relationship via CompartmentDto.ContentIds:** ✅ CONFIRMED (updated Q26)
Each container-capable part stores a `CompartmentDto` with `List<string> ContentIds`. This is the single source of truth for "what is in what". On load, build the containment tree by matching IDs. This approach:
- Avoids circular references
- Makes nesting implicit (a container's ContentIds can include another container's ItemId)
- Works with the existing `items.json` flat list pattern
- Supports Q15 (no-modify-while-nested is a runtime rule, not a persistence concern)
- Multi-compartment containers have multiple `CompartmentDto` entries across their parts (Q26)

**R10 — Scrap Persistence Strategy:** ✅ CONFIRMED (updated Q28)
With FurnitureEntity eliminated (Q28), scrap persistence is simplified:
1. **Scrap from any destroyed AssembledItem container** — mark it `IsScrap = true`, update mass, add `GameSecondsCreated`. Keep in `items.json`. Floor position via `DroppedItemEntityDto`.
2. **Non-item debris** (environmental, not from a container) — uses `ScrapPlacedObjectDto` in `CelestialBodyStateDto.ScrapItems`. Contains: position, MaterialId, Mass, GameSecondsCreated.
Both types auto-cleanup after 1 game-day via `ScrapCleanupService` (Q23).

---

## 4. Migration Difficulty Assessment

> **Note (Q7):** No backward compatibility required. This is a clean break. Old saves will not load.

| Change | Difficulty | Risk | Dependencies |
|--------|-----------|------|-------------|
| **GameTimeService (Q13, Q16)** | **Low** | Low | New foundational service. Needs `TotalGameSeconds` in `savegame-session.json` (P2, Q22). Resume on load, no offline time. |
| Corpse = dead CreatureEntity | **Medium** | Low | AI queries need IsDead filter. **Persistence (P1, P9):** `MonsterInstanceDto` gains death/decay fields, `CorpseEntityDto` eliminated. |
| Corpse decay system (Q9, Q13) | **Medium** | Low | Needs DecayStage enum, CorpseDecayService using GameTimeService. **Persistence (P9):** `DecayStage` as int, `GameSecondsSinceDeath` replaces `Age`. |
| IContainer interface (volume + weight) | **Medium** | Low | New interface with volume/weight tracking. **Persistence (P5):** `ItemDto` gains nullable container fields. |
| **AssembledItem unification (Q25, Q28)** | **Medium** | Medium | **UPDATED.** FurnitureEntity eliminated. Furniture is AssembledItem with `IsPlaceable = true`. `IWorldPresence` on AssembledItem. `FurnitureEntityDto` eliminated — saves as `ItemDto`. Container capability from parts (Compartments). |
| Hand slots replacing body container (Q5, Q12, Q18) | **Medium** | Medium | Count = SpeciesDefinition.HandCount. 0 hands = no interaction (Q18). **Persistence (P3, P10):** new `HandSlotDto` on character and monster DTOs. |
| Container nesting — simplified (Q6, Q15) | **Low** | Low | No modify-while-nested. Weight snapshot. **Persistence (P12):** nesting is implicit via ContainedItemIds. |
| Scrap item model (Q11, Q17, Q23) | **Low-Medium** | Low | IsScrap flag. Red X visual overlay (Q17). Auto-cleanup after 1 game-day (Q23). **Persistence (P6, P13, R10):** `ItemDto.IsScrap` + `ScrapPlacedObjectDto` with `GameSecondsCreated`. `ScrapCleanupService` needed. |
| Storage on containers — InventoryDto removed (Q21) | **High** | Medium | Rethinks entire inventory model. **`InventoryDto` eliminated (Q21).** Items owned by containers via `ContainedItemIds` (R9). Hand-held items via `HandSlotDto`. Materials/ResourceChunks need new home. **Persistence (P4, P5, R9).** |
| CreatureEntity no longer extends PhysicalBase | **High** | High | Breaks inheritance chain, every place that casts/accesses PhysicalBase fields on creatures needs updating |
| ItemInstance implements IComposite | **Low** | Low | Already stores parts, just needs interface |
| **PlacedObject with location context (Q24)** | **Low** | Low | **RENAMED from FloorObject.** `PlacedObject` runtime proxy. `PlacedExamineService`. `PlacedObjectDetail`. **Persistence (P7, R8):** runtime proxy, not persisted directly. Everything IS saved in typed lists. |
| **PlacedExamineService (Q10, Q14, Q19, Q42)** | **Low** | Low | Read-only hydration. Name/weight/material only (Q14). Feature-driven expansion (Q19). Handles `IsDeferredContent` hydration (Q42). No persistence impact. |
| Multi-material composition | **Very High** | High | Touches every physical object. **Deferred (Q3).** |
| Tissue-material mapping (Q4) | **Low** | Low | Mapping table from BodyPartTissue to MaterialDef. Enhances damage resolution. |
| **Persistence DTO restructure** | **Medium** | Medium | Clean break (Q7) simplifies. Requires: new DTOs (HandSlotDto, ScrapPlacedObjectDto), expanded DTOs (MonsterInstanceDto, ItemDto with container/compartment/equipment fields, CharacterDto), removed DTOs (CorpseEntityDto, InventoryDto, FurnitureEntityDto). GameSettings expansion (P11). |
| **GameSettings expansion (P11)** | **Low** | Low | Add `GameTimeMultiplier`, `CanCorpsesRot`, decay timing fields to `GameSettings`. Simple property additions with defaults. |
| **Split save files (Q22)** | **Medium** | Medium | Split `savegame.json` into `savegame-session.json` + `savegame-world.json`. New SemaphoreSlim gates in `DesktopStorageClient`. Atomic save pattern (write-then-rename). (P14) |
| **ScrapCleanupService (Q23)** | **Low** | Low | Periodic service checks `GameSecondsCreated` on scrap items. Removes scrap after 1 game-day (86400 game-seconds). Depends on GameTimeService. (P13) |
| **EquipmentSlot retirement + body-part equipment (Q32, Q48, G7)** | **High** | High | **NEW.** `EquipmentSlot` enum retired. Equipment binds to `BodyPartComponent.WornItems` via `WornItemEntry`. `BodyPartWearCapability` data-driven per species. `EquipService` replaces `Equipment` class. Requires species definition data for all wear capabilities. |
| **Wear layer system (Q34, Q38, Q46, Q55, Q59, S5)** | **Medium** | Medium | **UPDATED (Q59, S5).** `WearLayerConfig` per material definition. `MaterialCategoryGroup` renamed: LightLayer/MediumLayer/HeavyLayer (was Single/Double/Triple). FIXED slot costs: 1/2/3. MaxWearSlots standardised to 6. No "all remaining" concept. Equip-order constraint (S5): innermost-layer-first. EquipService checks material group + layer order. |
| **Multi-compartment containers (Q26, Q29, Q30, Q31)** | **Medium** | Medium | **NEW.** `Compartment` per container-capable `ItemPartComponent`. Independent volume/weight/access-speed per compartment. `IsDetachable` flag. UI shows per-compartment sections. |
| **Three equip modes (Q43, R16)** | **Medium** | Medium | **NEW.** `EquipMode` enum: Individual, Separable, Inseparable. Inseparable items wearable with missing parts (coverage gap). Depends on body-part equipment system + armour coverage. |
| **Organ system (Q36, Q45, R11)** | **High** | Medium | **NEW.** Organs as child `BodyPartComponent` with `ParentBodyPartId`/`ChildOrganIds`. `OrganDefinition` per species. Custom organs (fire gland, venom sac). Species-defined counts. Depends on body part restructure. |
| **Armour coverage model (Q33, Q39, G2)** | **High** | High | **NEW.** `ArmourPartCoverage`: BodyPartId, CoveragePercent, ThicknessAtPart, durability. Multi-part armour covers multiple body parts. Per-part degradation. Depends on body-part equipment + equip modes. |
| **Combat Damage Pipeline (G5, R18)** | **Very High** | High | **NEW, UPDATED (Q73).** 9-step `DamagePipelineService` with **configurable step chain (Q73)** via `PipelineStepConfig`. Integrates HitLocation (existing), ArmourResolution (new), Wound (existing), TissueDepth (new), WoundDepth (new), OrganDamage (new), InjuryEffects (new), CriticalInjury (new), Bleed (existing). Default runs all 9 steps. Reduced configs for non-combat damage (Q73). Depends on organ system, armour coverage, injury effects. |
| **Injury effect system (Q37, Q40, G3, R12)** | **High** | Medium | **NEW.** Data-driven `InjuryEffectDefinition`. Both immediate and over-time effects. Species-specific effects. `InjuryEffectService` applies effects from pipeline. Depends on organ system. |
| **Death timer system (G4, R13)** | **Medium** | Medium | **NEW.** `DeathTimer` per vital organ. Brain = instant. Heart = timed. Multiple concurrent timers. Shortest wins. Healing can pause. Depends on organ system. |
| **Weapon penetration modifiers (Q44, R14, R20)** | **Low** | Low | **NEW.** Weapon type modifiers for `WoundDepthService`. Piercing = depth bonus, slashing = penalty, blunt = bone bonus. Data-driven per weapon type. |
| **Per-finger ring configuration (Q47, R19)** | **Low** | Low | **NEW.** Finger body parts with `MaxRings` in `BodyPartWearCapability`. Depends on body-part equipment system. |
| **Deferred content for placed containers (Q42, R17)** | **Low** | Low | **NEW.** `IsDeferredContent` on PlacedObject. Lazy hydration on first interaction. Contents generated on demand, then persisted. |
| **SpeciesDefinitionService (S1/R22, Q49)** | **Medium** | Low | **NEW.** Service to load/cache species JSON files. One file per species. DataAccess loads, Core consumes via interface. Contains body parts, organs, wear capabilities, initial loadouts. |
| **DamageReport value object (S2/R23)** | **Low** | Low | **NEW.** Return type from `DamagePipelineService.ResolveDamage`. Captures all 9-step outcomes. Enables combat log, damage preview, unit testing. |
| **ArmourPartCoverage ItemPartId (S3/R24)** | **Low** | Low | **NEW.** `ItemPartId` field on `ArmourPartCoverage`. References owning armour part for intact-check. Critical for Inseparable items. |
| **DeferredContentGeneratorRegistry (S4/R25)** | **Low** | Low | **NEW.** Registry pattern mapping container type to content generator. `PlacedExamineService` delegates hydration. Extensible for new container types. Registers at startup — fail-fast (Q57). |
| **Equip-order constraint (S5/R26), UPDATED (Q61, S10)** | **Low** | Low | **UPDATED.** EquipService enforces innermost-layer-first ordering and **strict reverse unequip (Q61)**. Uses `MaterialCategoryGroup.LayerOrder` integer comparison (S10). Rejects violations in both directions. No auto-cascade on unequip. Severance bypasses ordering. |
| **SpeciesDefinitionService coherence validation (S6/R27)** | **Low** | Low | **NEW.** Validate organ/body-part reference integrity on species JSON load. ParentBodyPartId and ChildOrganIds must reference valid entries. Fail-fast with descriptive errors. No schema validation (Q56). |
| **DamageReport armour-break events (S7/R28)** | **Low** | Low | **NEW.** `ArmourBreakEntry` list on DamageReport. Captures which parts broke, scrap created, body parts exposed. Feeds combat log directly. Works with all equip modes. |
| **Monster armour at dungeon generation (Q60)** | **Low** | Low | **NEW.** Monster armour generated procedurally during dungeon generation. Stored per dungeon with monster instance. Same pattern as weapon generation. Not deferred content. |
| **DamageReport object pooling (Q58)** | **Low** | Low | **NEW.** Pool and reuse DamageReport instances. Reset fields on acquire. Reduces GC pressure in large battles. **Single-threaded Stack (Q64).** |
| **CombatOutcomeProcessor (Q62, S9/R30)** | **Medium** | Low | **NEW.** Service consuming `DamageReport` to perform all combat side effects: durability updates, scrap creation, worn item removal, wound/injury application, death timers, UI events. Depends on DamageReport, EquipService, PlacedObject. Pipeline becomes pure calculation. |
| **Configurable MaxWearSlots (Q63, S8/R29)** | **Low** | Low | **NEW.** `BodyPartWearCapability.MaxWearSlots` configurable per species/body part instead of standardised constant. Default 6. Species JSON files specify overrides. No code change needed — field already exists as `int`. |
| **LayerOrder on MaterialCategoryGroup (S10/R31)** | **Low** | Low | **NEW.** `int LayerOrder` field on `MaterialCategoryGroup` for data-driven equip/unequip ordering. LightLayer=1, MediumLayer=2, HeavyLayer=3. EquipService uses integer comparison. |
| **SeveranceService (Q65, S11/R32)** | **Medium** | Medium | **NEW, UPDATED (Q69, Q72, Q75, Q76, Q81, S14/R35, S16/R37).** Dedicated service for body part severance cascading effects: worn item detachment (bypasses unequip-order), child organ destruction, data-driven bleed spike per species/body part (Q72) with zero-rate skip (Q76), limb+items as single PlacedObject with **armour converted to scrap via ContainerDestructionService pattern (Q75)** and **non-armour items surviving intact (S16)**. **Scrap is reprocessable in processing scene (Q81)** — same path as container scrap (R7). Returns SeveranceReport (S14) with WornItemsAsScrap/SurvivingItems split (S16/R37). Called by CombatOutcomeProcessor. Depends on EquipService, PlacedObject, organ system, species definitions. |
| **CombatService orchestrator (Q68, S12/R33)** | **Low** | Low | **NEW, UPDATED (Q70, Q71, Q74, Q77, Q80, Q82, S13/R34, S15/R36).** Thin orchestrator owning combat flow: pipeline -> processor -> pool return. **Combat damage only (Q70)** — no fall/poison/environmental (future EnvironmentalDamageService S17). CombatSource parameter (S13) for attribution, including **self-inflicted damage handling (Q77)** — **no special AI behaviour on self-damage (Q82)**. **Spell attacks use AttackDefinition via CombatTarget (Q80).** Multi-target batch with **CombatTarget value object (S15/R36)** for AoE (Q71). **Multiple attacks per creature (Q74)** via multiple CombatTarget entries. Depends on DamagePipelineService, CombatOutcomeProcessor, DamageReport pool. |
| **CombatSource (S13/R34)** | **Low** | Low | **NEW, UPDATED (Q77, Q78).** Enum or interface identifying attacker: CreatureSource, TrapSource, EnvironmentalCombatSource. **Supports self-inflicted damage (Q77)** — AI retaliation logic guards against self-target. **Combat-only (Q78)** — non-combat environmental damage uses separate `EnvironmentalSource` value object. Passed to CombatService and CombatOutcomeProcessor for combat log attribution, AI retaliation, experience/kill tracking. |
| **SeveranceReport (S14/R35)** | **Low** | Low | **NEW, UPDATED (Q75, Q76, S16/R37).** Value object returned by SeveranceService. **WornItemsAsScrap + SurvivingItems split (S16)** replaces generic ItemsDetached. Scrap uses ContainerDestructionService pattern (Q75). BleedRateApplied = 0 when skipped (Q76). Consumed by CombatOutcomeProcessor for UI event consolidation. Consistent with DamageReport pattern. |
| **SeveranceBleedRate in species definition (Q72)** | **Low** | Low | **NEW.** Per-body-part `SeveranceBleedRate` field in species JSON. Data-driven bleed rates for severance: larger limbs bleed more, species-specific modifiers. Zero rate = no bleed (Q76). Loaded by SpeciesDefinitionService. |
| **CombatTarget value object (S15/R36)** | **Low** | Low | **NEW, UPDATED (Q79, Q80, Q84).** Lightweight value object: `{ CreatureEntity Target, AttackDefinition Attack, BodyPartComponent? ForcedHitLocation }`. Used by `CombatService.ResolveCombatBatch`. One entry per attack instance (Q74). Optional ForcedHitLocation for aimed strikes with **configurable accuracy penalty per body part (Q79)** — **penalty data lives on BodyPartComponent definition (Q84)**, each body part type declares its `AimedStrikePenalty`. **Spell attacks use CombatTarget with spell's AttackDefinition (Q80)** — spells can miss, no separate path. |
| **PipelineStepConfig (Q73)** | **Low** | Low | **NEW.** Configures which DamagePipelineService steps execute. Default runs all 9 steps. Reduced configs skip HitLocation/ArmourResolution for non-combat damage. Static factories for common configs. |
| **EnvironmentalDamageService (S17/R38)** | **Low** | Low | **NEW — PLACEHOLDER, UPDATED (Q78, Q83).** Reserved service name for future non-combat damage (fall, poison, lava, drowning). **Two methods (Q83):** `ApplyInstantDamage` (one-shot) and `ApplyOverTimeDamage` (tick-based with GameSeconds rate). Uses **EnvironmentalSource (Q78)** for attribution (not CombatSource). Calls DamagePipelineService with reduced PipelineStepConfig (Q73). Not implemented until non-combat damage is in scope. Prevents CombatService scope creep (Q70). |
| **EnvironmentalSource (Q78)** | **Low** | Low | **NEW, UPDATED (Q85).** Value object for non-combat damage attribution: `DamageTypeName` (e.g. "Lava", "Fall"), optional `SourceDescription`. Used by death log and UI. No attacker entity. XP attribution: no XP for environmental deaths. Separate from CombatSource to keep CombatSource combat-only. **Persisted as cause-of-death (Q85)** alongside CombatSource — enables death screen, obituary, post-mortem review. |

### Recommended Migration Order

> **Updated to include Q24-Q87 systems. Combat pipeline and equipment overhaul are the largest additions. Species definition service is a new foundational dependency. Q59 simplifies wear layer system (fixed costs, MaxWearSlots configurable Q63). S5-S17 add equip-order, validation, armour-break reporting, configurable MaxWearSlots, CombatOutcomeProcessor, LayerOrder, SeveranceService with SeveranceReport (WornItemsAsScrap/SurvivingItems split S16), CombatService orchestrator with CombatSource attribution (including self-inflicted Q77), CombatTarget value object (S15) with multi-target batching and aimed strikes (with accuracy penalty Q79, penalty data on BodyPartComponent Q84), configurable pipeline steps (Q73), EnvironmentalDamageService placeholder (S17) with EnvironmentalSource (Q78) and instant/over-time split (Q83, tick lifecycle deferred Q87), spell attacks via CombatTarget (Q80, shape deferred Q86), scrap reprocessing from severance (Q81), no special AI self-damage behaviour (Q82), and cause-of-death persistence (Q85).**

1. **GameTimeService + SaveGameDocument.TotalGameSeconds + GameSettings expansion** — foundational, zero dependencies, needed by corpse decay and scrap cleanup (Q13, P2, P11)
2. **Split save files** — structural change to persistence layer, best done early before other DTO changes (Q22, P14)
3. **Species definition files + SpeciesDefinitionService** — foundational data source for body parts, organs, wear capabilities, loadouts. Many systems depend on this. (Q49, S1/R22)
4. **IContainer (volume + weight) + ItemDto container fields** — foundational for all storage (Q1, P5)
5. **AssembledItem unification + PlacedObject rename** — FurnitureEntity eliminated, AssembledItem gains IWorldPresence/flags, Floor->Placed throughout (Q24, Q25, Q28)
6. **Multi-compartment containers** — Compartment model on ItemPartComponent, per-compartment volume/weight/access (Q26, Q29, Q30, Q31). Single-compartment label suppression (Q52)
7. **Container destruction pipeline + Scrap model + ScrapCleanupService** — depends on IContainer, AssembledItem, GameTimeService. Includes 1-game-day cleanup (Q1, Q2, Q11, Q23, R10, P13)
8. **Hand slots + HandSlotDto** — replaces body container, species-driven count (Q5, Q12, Q18, P3, P10)
9. **Corpse = dead creature + MonsterInstanceDto expansion** — merge corpse into monster DTO, add death/decay fields, remove CorpseEntityDto (Q9, Q13, P1, P9)
10. **PlacedObject with location context + PlacedExamineService + Deferred content + DeferredContentGeneratorRegistry** — runtime proxy, deferred hydration, registry pattern for content generators (Q14, Q17, Q19, Q42, P7, R17, S4/R25)
11. **Organ system** — organs as child body parts, OrganDefinition per species, custom organs (Q36, Q45, R11)
12. **Body-part equipment system + EquipmentSlot retirement** — WornItems on BodyPartComponent, WornItemEntry, EquipService, data-driven BodyPartWearCapability with MaxWearSlots. LARGEST single change. (Q32, Q48, G7, R21)
13. **Wear layer system + Material-based category groups + Equip-order + LayerOrder** — WearLayerConfig on MaterialDefinition (Q55), MaterialCategoryGroup renamed LightLayer/MediumLayer/HeavyLayer with FIXED slot costs 1/2/3 (Q59), `int LayerOrder` for data-driven ordering (S10/R31), MaxWearSlots configurable per species/body part with default 6 (Q59, Q63, S8/R29), equip-order innermost-first (S5/R26), strict reverse unequip (Q61), EquipService checks material group + LayerOrder integer comparison (Q34, Q38, Q46, Q55, Q59, S5, Q61, Q63, S8, S10)
14. **Three equip modes** — Individual/Separable/Inseparable lifecycle rules. Inseparable items equippable with missing parts (Q53). Depends on body-part equipment (Q43, R16)
15. **Per-finger ring configuration** — finger body parts with MaxRings (Q47, R19)
16. **Armour coverage model + ItemPartId (S3)** — ArmourPartCoverage with ItemPartId for intact-check, multi-part coverage, per-part degradation to scrap (Q33, Q39, G2, G6, R15, S3/R24)
17. **Weapon penetration modifiers** — weapon type depth modifiers for WoundDepthService (Q44, R14, R20)
18. **Combat Damage Pipeline + DamageReport + PipelineStepConfig** — 9-step DamagePipelineService as **pure calculation** (Q62, S9/R30) with **configurable step chain (Q73)** via `PipelineStepConfig`. Returns DamageReport value object (S2/R23). Single-threaded Stack pool (Q64). Pipeline reads live state directly (Q67). Default config runs all 9 steps; reduced configs for non-combat damage. Integrates all new systems. Depends on organ system, armour coverage, injury effects, weapon penetration. (G5, R18, Q73)
19. **CombatOutcomeProcessor** — consumes DamageReport and performs all combat side effects: durability updates, scrap creation, worn item removal, wound/injury application, death timers, UI events with CombatSource attribution (S13/R34). Delegates severance to SeveranceService and consumes SeveranceReport (S14/R35). Supports batch processing for multi-hit/AoE (Q66). (Q62, S9/R30, Q65, S11, S13, S14)
20. **SeveranceService + SeveranceReport** — handles all body part severance cascading effects: worn item detachment, organ destruction, data-driven bleed spike per species/body part (Q72) with **zero-rate skip (Q76)**, limb+items as single PlacedObject with **armour converted to scrap via ContainerDestructionService pattern (Q75)** and **non-armour items surviving intact (S16/R37)**. Returns SeveranceReport with **WornItemsAsScrap/SurvivingItems split (S16)**. Called by CombatOutcomeProcessor. Depends on EquipService, PlacedObject, organ system, species definitions. (Q65, Q69, Q72, Q75, Q76, S11/R32, S14/R35, S16/R37)
21. **CombatService orchestrator + CombatSource + CombatTarget** — thin orchestrator owning combat flow: pipeline -> processor -> pool return. **Combat damage only (Q70).** CombatSource parameter for attribution (S13/R34) with **self-inflicted damage support (Q77)** — AI guards against self-retaliation, **no special AI behaviour on self-damage (Q82)**. **CombatTarget value object (S15/R36)** with optional `ForcedHitLocation` for aimed strikes with **configurable accuracy penalty per body part (Q79)** — **penalty data on BodyPartComponent definition (Q84)**, `AimedStrikePenalty` field per body part type. **Spell attacks use AttackDefinition via CombatTarget (Q80)** — spells can miss, no separate path. **Spell AttackDefinition shape deferred (Q86).** Multi-target batch for AoE hitting multiple creatures (Q71). **Multiple attacks per creature via multiple CombatTarget entries (Q74).** Single entry point for AI, player, traps. Depends on DamagePipelineService, CombatOutcomeProcessor. (Q68, Q70, Q71, Q74, Q77, Q79, Q80, Q82, Q84, Q86, S12/R33, S13/R34, S15/R36)
22. **EnvironmentalDamageService (placeholder) + EnvironmentalSource** — reserved service for future non-combat damage (fall, poison, lava, drowning). **Two methods (Q83):** `ApplyInstantDamage` for one-shot damage, `ApplyOverTimeDamage` with tick rate for sustained damage. **Tick lifecycle deferred (Q87).** Uses **EnvironmentalSource (Q78)** value object for attribution (DamageTypeName, optional SourceDescription) — separate from CombatSource. **Both EnvironmentalSource and CombatSource persisted as cause-of-death (Q85)** — enables death screen, obituary, post-mortem review. Calls DamagePipelineService with reduced PipelineStepConfig (Q73). Not implemented until non-combat damage is in scope. Prevents CombatService scope creep (Q70). (S17/R38, Q78, Q83, Q85, Q87)
23. **Injury effect system** — data-driven InjuryEffectDefinition, species-specific effects, immediate + timed (Q37, Q40, G3, R12)
24. **Death timer system** — per-vital-organ DeathTimer, multiple concurrent timers. Healing deferred (Q54). (G4, R13)
25. **Character initial equipment + monster loadout generation** — players get basic clothes from JSON, monsters get random armour sets generated at dungeon creation time and stored per dungeon (Q60). Depends on species definitions + equipment system (Q51, Q60)
26. **Storage on containers + InventoryDto removal** — large refactor, depends on IContainer, hand slots, container DTOs. InventoryDto eliminated (Q15, Q21, P4, R9)
27. **ItemInstance : IComposite + Tissue-material mapping** — small enhancements (Q4)
28. **Detach CreatureEntity from PhysicalBase** — major hierarchy restructure
29. **Multi-material composition** — last, biggest, deferred indefinitely (Q3)

---

## 5. Resolved Questions

| # | Question | Decision | Design Impact |
|---|----------|----------|---------------|
| Q1 | Container capacity model? | **Volume + weight.** If weight limit exceeded the container is destroyed and becomes a scrap version of itself. | `IContainer` needs `MaxVolume`, `MaxWeight`, `CurrentVolume`, `CurrentWeight`. Overweight triggers destruction event. Need a `ScrapItem` concept or a `LifecycleState.Destroyed` on `AssembledItem`. |
| Q2 | Can furniture be destroyed? Contents spill? | **Yes and yes.** Destroyed furniture spills contents onto the floor. | `FurnitureEntity` implements `IDamageable`. On destruction: iterate `Contents`, create a `FloorObject` for each. Need a `ContainerDestructionService`. |
| Q3 | Multi-material composition needed now? | **Not in this phase.** Design to support it, but do not implement. | Keep single `MaterialId`. Architecture leaves room for `MaterialComposition` as an additive Phase 2 change. No action required now. |
| Q4 | BodyPartTissue maps to materials for damage resolution? | **Yes, this makes sense.** Tissue-to-material mapping confirmed. | `BodyPartTissue` enum values each map to a `MaterialDef` (Skin -> mat_skin, Flesh -> mat_flesh, Bone -> mat_bone). Damage calculations can resolve material hardness per tissue layer. |
| Q5 | Does the player always have a "body" container? | **Hands only.** Each hand can hold one item, but only if that hand has nothing equipped. No pockets. | Replace `BodyContainer` with `HandSlot` concept. A creature has N hand slots (species-dependent). A hand slot is occupied by either an equipped item or a held item, never both. Zero-container inventory is possible — creature must find a bag to carry more. |
| Q6 | Can containers nest? Max depth? | **Yes, infinite recursive in principle, hard limit of 10 to prevent crashes.** Preferred hierarchy example: Chest -> Backpack -> Pouch (3 levels). **Simplified by Q15:** cannot modify contents of a nested container — must take it out first. Weight is snapshot-at-insertion. | `IContainer` nesting capped at depth 10. No real-time weight cascade (Q15). Weight snapshot at insertion. `TryAdd` rejects if depth exceeded or if container being added is itself currently stored in another container. |
| Q7 | Save-game backward compatibility? | **No. Clean break.** | No migration code needed. Simplifies all structural changes. Old saves will not load. |
| Q8 | Extend BodyPartType to botanical? | **Not now.** | No changes to `BodyPartType` enum in this phase. Can be added later without structural impact. |
| Q9 | Corpse decay over time? | **Yes.** Three stages: Fresh, Rotten, Skeleton. Implement the system but gate it behind a **global setting** `CanCorpsesRot` (default false) until textures are ready. | `DeathState` gains `DecayStage` enum (Fresh/Rotten/Skeleton). A `CorpseDecayService` advances stage based on `TimeSinceDeath`. Rendering switches appearance per stage. Global flag in settings controls whether decay advances. |
| Q10 | FloorObject interactable before pickup (examine)? | **Yes for examine.** Makes the floor object temporarily complex. Behaviour is case-by-case depending on the item. | Need a `FloorExamineService` that can hydrate a `FloorObject` into a temporary detail view. This is a read-only operation — does not pick up or move the object. May create a transient detail object for the UI to display. The complexity of what examining reveals is item-type-dependent. |
| Q24 | **"Floor" too specific — rename?** | **Renamed to "Placed".** `FloorObject` -> `PlacedObject`, `FloorExamineService` -> `PlacedExamineService`, `FloorObjectDetail` -> `PlacedObjectDetail`. `ScrapFloorObjectDto` -> `ScrapPlacedObjectDto`. | All references updated throughout: Layer 5 renamed to "Placed Objects". `PlacedObjectCategory` replaces floor-specific naming. Avoids confusion when objects are on shelves, tables, or other surfaces. |
| Q25 | **Furniture as composed object — where does it fit?** | **FurnitureEntity is eliminated.** Furniture is an `AssembledItem` with `IsPlaceable = true`. Container capability comes from parts (ItemPartComponent with Compartment). | `AssembledItem` gains `bool IsPlaceable` and `bool IsWearable` flags. No separate FurnitureEntity class. Furniture is just an item that can be placed in the world. Simplifies hierarchy significantly. |
| Q26 | **Container capability from parts — how do multi-compartment containers work?** | **Each container-capable ItemPartComponent owns a Compartment.** A chest with 2 drawers = 2 parts with 2 compartments. Volume/weight independent per compartment. | `Compartment` class: `MaxVolume`, `MaxWeight`, `CurrentVolume`, `CurrentWeight`, `List<EntityId> Contents`, `bool IsDetachable`. Total container capacity = sum of compartments. |
| Q27 | **Connection between wearable and placed containers?** | **Same AssembledItem, different flags.** A backpack can be both wearable AND placeable. Flag combination determines allowed interactions. | `IsPlaceable` and `IsWearable` are not mutually exclusive. A backpack is `IsWearable = true, IsPlaceable = true`. A chest is `IsPlaceable = true, IsWearable = false`. |
| Q28 | **FurnitureEntity collapse into AssembledItem?** | **Yes, confirmed.** FurnitureEntity class eliminated entirely. Furniture is AssembledItem with `IsPlaceable` and `IWorldPresence`. | `AssembledItem` implements `IWorldPresence` (position, rotation, segment). `FurnitureEntityDto` eliminated from persistence — furniture saves as `ItemDto` with `IsPlaceable = true`. |
| Q29 | **Detachable compartments — what happens when detached?** | **Detached compartment becomes a standalone PlacedObject with its contents.** | `Compartment.IsDetachable` flag. `ContainerDestructionService` handles detachment: creates a new PlacedObject from the detached part, contents stay inside. |
| Q30 | **Container access speed — per compartment or per container?** | **Per compartment.** A chest with a hidden drawer has different access speeds per compartment. | `Compartment` gains `float AccessSpeed`. Total access time = compartment-specific. UI shows per-compartment interaction. |
| Q31 | **Multi-compartment UI — how does the player interact?** | **Each compartment is a separate inventory panel section.** Player sees labeled compartments. | UI renders one section per `Compartment` in the container. Labels come from the owning `ItemPartComponent.PartDefinitionId`. |
| Q32 | **Body-part-based equipment — how does it replace EquipmentSlot?** | **Equipment binds to BodyPartComponent instances.** Each body part has a `WornItems` list. `EquipmentSlot` enum retired. | `BodyPartComponent` gains `List<WornItemEntry> WornItems`. `WornItemEntry`: `EntityId ItemId`, `int LayerIndex`, `string MaterialCategory`. Equipment is per-body-part, not per-abstract-slot. |
| Q33 | **Armour coverage — single part or multi-part?** | **Both.** A single armour piece can cover multiple body parts (chainmail covers torso + arms). An `ArmourPartCoverage` maps armour parts to body parts. | `ArmourPartCoverage`: `BodyPartId`, `float CoveragePercent`, `float ThicknessAtPart`. Damage pipeline checks coverage per body part hit. |
| Q34 | **Wear layers — how many per body part?** | **Configurable via MaterialCategoryGroup.** SingleLayer group = 1 slot, DoubleLayer = 2, TripleLayer = 3. | `WearLayerConfig` defines available layers per body part type and species. `MaterialCategoryGroup` enum: `SingleLayer`, `DoubleLayer`, `TripleLayer`. |
| Q35 | **Shield — held or worn?** | **Held.** A shield is held in a hand slot, not worn on a body part. It provides passive armour coverage while held. | Shield provides `ArmourPartCoverage` entries when held. `EquipService` detects held shields and applies coverage. Different from worn armour but uses same coverage model. |
| Q36 | **Organ model — containment only, wound depth only, or both?** | **Both.** Organs are child body parts (containment hierarchy) AND wound depth rolls determine organ hits during combat. | `BodyPartComponent.ParentBodyPartId` for hierarchy. `BodyPartComponent.ChildOrganIds` for containment. `WoundDepthService` uses probability rolls to determine if a wound reaches an organ. Both models coexist. |
| Q37 | **Organ damage effects — generic or species-specific?** | **Both.** Generic effects (bleeding, pain) apply universally. Species-specific effects (e.g., dragon fire gland explosion) are data-driven per organ type. | `InjuryEffectDefinition` is data-driven: `OrganType`, `EffectType`, `Severity`, `SpeciesFilter` (null = universal). |
| Q38 | **Material categories for wear layers — what are they?** | **Configurable groups.** SingleLayer: cloth, leather. DoubleLayer: cloth + chain. TripleLayer: cloth + chain + plate. Groups define allowed material types per layer. | `MaterialCategoryGroup` defines `List<MaterialCategory>` per group. Each `MaterialCategory` has allowed material types. Species/body-part defines which group applies. |
| Q39 | **Multi-part armour — coverage from individual parts?** | **Yes.** A full suit of armour is an AssembledItem. Each part contributes `ArmourPartCoverage` entries. Damage checks the specific part covering the hit body part. | Total armour at a body part = sum of `ArmourPartCoverage` from all worn items covering that part. Damage degrades the specific armour part, not the whole suit. |
| Q40 | **Injury effects — immediate or over time?** | **Both.** Immediate effects (severed limb) and over-time effects (infection, bleeding). Data-driven per injury type. | `InjuryEffectDefinition` has `bool IsImmediate` and `float DurationGameSeconds`. `InjuryEffectService` applies immediate effects instantly, schedules timed effects. |
| Q41 | **Flags (IsPlaceable, IsWearable) — correct approach for distinguishing container types?** | **Yes, flags are correct.** Simple boolean flags on AssembledItem distinguish behaviour capabilities. | Flags replace class hierarchy for container/equipment distinction. No separate WearableContainer or FurnitureEntity classes needed. |
| Q42 | **Can a backpack be placed as a functional container?** | **Yes.** Any container with `IsPlaceable = true` can be placed in the world. Dungeon-generated containers are lightweight until first interaction (`IsDeferredContent`). | `PlacedObject` gains `bool IsDeferredContent`. On first interaction, deferred containers generate their random contents. A placed backpack functions identically to a placed chest — same interaction model. |
| Q43 | **Equip modes — how many types?** | **Three.** Individual (parts equipped one-by-one), Separable (linked suit that can be disassembled), Inseparable (single piece that cannot be separated without breaking). | `EquipMode` enum: `Individual`, `Separable`, `Inseparable`. Inseparable items are one piece but composed of parts for damage tracking — e.g., magic cloth loses arm section if arm part destroyed. Still wearable with missing parts. |
| Q44 | **Weapon type affects organ targeting?** | **Yes.** A spear has better penetration chance to reach organs (e.g., piercing skull to hit brain). A sword can do it but is less effective due to usage pattern. | `DamagePipelineService` considers weapon type in `WoundDepthService` penetration calculation. Piercing weapons get bonus to depth rolls. Slashing weapons get penalty. Data-driven per weapon type. |
| Q45 | **Organ count — species-defined?** | **Yes.** Organs have a species-defined count (2 hearts, 3 kidneys possible). Some species may lack certain organs. Extensible for new organ types with special abilities. | `OrganDefinition`: `string OrganType`, `int Count`, `bool IsVital`, `float DeathTimerSeconds`, `string SpecialAbilityId` (nullable). Monster-specific organs possible (fire gland, venom sac). Flexible: any combination of organs per species. |
| Q46 | **Wear layer material categories — how configured?** | **Configurable groups.** SingleLayer group, DoubleLayer group, TripleLayer group. Each group lists which material types can occupy each layer slot. | `MaterialCategoryGroup` is an enum with associated configuration. Each group defines ordered layer slots with allowed material types per slot. Body part type + species determines which group applies. |
| Q47 | **Ring slots — per hand or per finger?** | **Per finger.** Configurable how many rings fit on a single finger (species with long fingers may allow more). | `BodyPartWearCapability` for finger body parts includes `int MaxRings`. Ring is a wearable item that targets finger body parts. Per-finger, not per-hand. |
| Q48 | **Wear/hold capabilities — hard-coded or data-driven?** | **Data-driven.** Per species, per body part type. Defines what can be worn/held on each body part. | `BodyPartWearCapability` is loaded from species definition data. Each body part type gets its wear/hold config from data, not code. Allows easy addition of new species with unique equipment rules. |
| Q49 | **Species definition file format?** | **JSON, one file per species.** Species definitions stored in `species/{speciesId}.json`. | `SpeciesDefinitionService` (S1) loads and caches from JSON files. Contains: body part configs, organ definitions, hand count, wear capabilities, initial equipment loadouts. Read-only reference data. |
| Q50 | **Deferred content persistence — save contents or just the flag?** | **Save only `IsDeferredContent = true`.** Do not pre-generate contents. Contents vary across loads — acceptable. | Only the boolean flag is persisted. The hero has no idea what is in an unopened container. Contents generated on first interaction, then persisted normally. No wasted storage for thousands of unopened dungeon containers. |
| Q51 | **Character initial equipment — how defined?** | **Monsters: randomly generated armour sets. Players: basic clothes defined per character in JSON files for now.** Future: proper UI (like assembly canvas). | Species definition includes initial equipment loadout. Player characters start with basic clothes defined in their character JSON. Monster equipment is procedurally generated from available materials and definitions. |
| Q52 | **Multi-compartment UI label — always show?** | **Suppress label when only one compartment.** Only show compartment labels when there are multiple. | UI renders compartment sections: if `Compartments.Count == 1`, omit the label. If `>1`, show labels from owning `ItemPartComponent.PartDefinitionId`. |
| Q53 | **Inseparable armour with missing parts — can it still be equipped?** | **Yes.** It can still be equipped normally. Missing parts just create coverage gaps. | `EquipService` allows equipping Inseparable items with destroyed parts. `ArmourPartCoverage` entries for destroyed parts are inactive. Body parts under destroyed sections are exposed. |
| Q54 | **Healing system for death timers — implement now?** | **Deferred.** Healing/intervention is future scope. Too much to add alongside current work. | `DeathTimer` runs to completion once started. No pause/remove mechanism yet. Healing system will be designed separately later. Death timer infrastructure supports future healing hooks. |
| Q55 | **MaterialCategoryGroup — per species or per material type?** | **Per material type.** Cloth is thin/flexible so it can layer. Metal is bulky so it cannot. The material itself determines layerability. | `MaterialCategoryGroup` moves from `BodyPartWearCapability` to the material definition. `WearLayerConfig` becomes a property of `MaterialDefinition`. Body parts have `MaxWearSlots` (total capacity). Each material declares how many slots it consumes via its group. |
| Q56 | **Species JSON schema validation?** | **No validation at this time.** No JSON schema validation for species definition files. | Only structural coherence validation (S6) is performed on load — organ/body-part reference integrity. No formal schema enforcement. Keeps it simple for now. |
| Q57 | **DeferredContentGeneratorRegistry — when to register?** | **At startup (eager).** All content generators register at application startup. | Fail-fast if a generator is missing — ensures all generators are available before any dungeon interaction. No lazy/on-demand registration. |
| Q58 | **DamageReport — allocation strategy?** | **Whatever is most performant.** Use object pooling to reduce allocation pressure in large battles. | `DamageReport` instances pooled and reused. Reset all fields on acquire from pool. Avoids GC pressure from many combat hits per frame. |
| Q59 | **Wear slot costs — fixed or "all remaining" for heavy materials?** | **Fixed numeric costs.** Cloth=1, Leather=2, Metal=3. MaxWearSlots=6 per body part. No "all remaining" concept. | `MaterialCategoryGroup` renamed: SingleLayer->HeavyLayer, DoubleLayer->MediumLayer, TripleLayer->LightLayer. All slot costs are fixed integers. MaxWearSlots standardised to 6. Allows flexible combinations: 6 cloth, 3 cloth + 1 metal (4 used), 1 cloth + 1 leather + 1 metal (6 full), etc. Simple and flexible. |
| Q60 | **Monster armour — when generated?** | **At dungeon generation time.** Each monster is assigned its own armour, stored per dungeon. Same pattern as existing weapon generation. | Monster armour generated procedurally during dungeon generation alongside monster placement. Armour stored per dungeon with each monster instance. Not deferred — generated at dungeon creation, persisted with dungeon state. |
| Q61 | **Unequip order — any layer freely or strict reverse?** | **Strict reverse order — outer layer first (Q61).** Must remove outermost (highest LayerOrder) before inner layers. No auto-cascade. Player manually removes in order. | `EquipService.Unequip` rejects removal if an outer-layer item is still present above the target. Symmetric with equip-order (S5): equip inner-first, unequip outer-first. Uses `MaterialCategoryGroup.LayerOrder` integer comparison (S10). Severance bypasses ordering. |
| Q62 | **Armour scrap from pipeline or separate service?** | **Separate service (Q62, S9).** `DamagePipelineService` is pure calculation — returns `DamageReport` only. Does NOT create scrap, update equipment, or fire events. | New `CombatOutcomeProcessor` service consumes `DamageReport` and performs all side effects: applies durability changes, creates scrap from `ArmourBreakEntry`, updates worn items, starts death timers, fires UI events. Pipeline testable in isolation. |
| Q63 | **MaxWearSlots — constant or configurable?** | **Configurable per species/body part (Q63, S8).** Default is 6. Each species definition can override per body part type. | `BodyPartWearCapability.MaxWearSlots` remains `int` field. Species JSON files specify overrides. Dragon torso could be 9 (massive frame), fairy arm could be 3 (tiny limb). Human torso uses default 6. |
| Q64 | **DamageReport pool — thread-safe?** | **Single-threaded for now (Q64).** Simple `Stack<DamageReport>` pool. No concurrent pool needed. | Gameplay logic is single-threaded. `Stack<DamageReport>` suffices. Can upgrade to `ConcurrentBag` if multi-threading is added later. No over-engineering for current architecture. |
| Q65 | **Severance — inline in CombatOutcomeProcessor or separate service?** | **Separate SeveranceService (Q65, S11).** Body part severance has complex cascading effects that would bloat CombatOutcomeProcessor into a god class. | New `SeveranceService` handles all severance cascading effects: worn item detachment (bypasses unequip-order Q61), child organ destruction, bleed rate spike, severed limb becomes PlacedObject. Called by CombatOutcomeProcessor when `WoundSeverity = Severed`. |
| Q66 | **Multi-hit attacks — process one at a time or batch?** | **Batching (Q66).** Multi-hit/AoE attacks produce multiple DamageReports processed as a batch. | `CombatOutcomeProcessor` gains `ProcessBatch(target, List<DamageReport>)`. Mutation steps (1-4) run per report. UI events consolidated into single batch: summary combat log entries, batched armour break notifications, single status update. `CombatService` collects reports then passes batch. |
| Q67 | **Pipeline state access — snapshot or live reads?** | **Read live state directly (Q67).** Pipeline reads current durability, wound state, worn items from live objects. Read-only access, no pre-snapshot. | Simple approach — avoids snapshot memory cost. Single-threaded gameplay (Q64) prevents mid-pipeline state changes. Pipeline is "functionally pure" (no writes) rather than "referentially transparent". If multi-threading is added later, Q67 would need revisiting (snapshot approach). |
| Q68 | **Combat flow orchestration — who owns the pipeline-to-processor-to-pool flow?** | **CombatService orchestrator (Q68, S12).** Thin service that owns the full combat resolution flow. Single entry point for all combat sources. | New `CombatService`: AI, player actions, traps all call it. Single-hit: `pipeline.ResolveDamage -> processor.ProcessOutcome -> pool.Return`. Batch: `collect reports -> processor.ProcessBatch -> return all to pool`. Manages DamageReport pool lifecycle. Callers do not need to know about pipeline/processor/pool internals. |
| Q69 | **Severed limb PlacedObject — single object or separate items?** | **Single PlacedObject (Q69).** Limb and attached worn items stay together. Worn armour is effectively scrap. | Severed limb becomes one PlacedObject (Category: BodyPart). Worn items remain on the limb but are treated as scrap — damaged beyond use. Player picks up the "arm with gauntlet" as one object. No need to separate items individually. Simplifies PlacedObject model. |
| Q70 | **CombatService — does it handle non-combat damage (fall, poison, lava)?** | **Combat only (Q70).** CombatService handles attack-based combat damage only. Non-combat damage types are future scope. | Fall damage, poison ticks, environmental hazards (lava, drowning) do NOT route through CombatService. These may use a separate simplified pipeline or direct application — they often skip armour resolution and hit location. Keeps CombatService focused on its combat orchestration responsibility. |
| Q71 | **Batch processing — single target or multi-target?** | **Multi-target (Q71).** AoE attacks hitting multiple creatures batch across targets. | `CombatService.ResolveCombatBatch(List<CombatTarget>, CombatSource)` accepts multiple creatures. Each target gets its own DamageReport(s) processed independently. Cross-target UI consolidation: "The fireball hits 3 enemies..." as a single summary log entry. `CombatTarget` pairs a creature with its attack(s). |
| Q72 | **Severance bleed rate — fixed multiplier or data-driven?** | **Data-driven per species and body part (Q72).** `SeveranceBleedRate` defined in species definition per body part type. | Larger limbs (leg) bleed more than smaller ones (finger). Species-specific: troll regeneration could reduce severance bleed. Defined alongside other body part properties in the species JSON file. No fixed multiplier — fully data-driven from species definitions. |
| Q73 | **Non-combat damage — separate pipeline or same with configurable steps?** | **Same DamagePipelineService with configurable step chain (Q73).** Non-combat damage (fall, poison, lava) reuses the pipeline with steps skipped as needed. | `PipelineStepConfig` controls which steps run. Environmental damage skips HitLocation and ArmourResolution (fall damage bypasses armour). Default config runs all 9 steps for combat. Future `EnvironmentalDamageService` (S17) calls the same pipeline with a reduced config. No separate calculation path needed. |
| Q74 | **CombatTarget — single or multiple attacks per target?** | **Multiple attacks per target (Q74).** A single `CombatTarget` holds one attack, but multiple `CombatTarget` entries can target the same creature. | Dual-wielding produces 2 CombatTarget entries for the same creature — one per weapon strike. Each is processed independently with its own DamageReport. `ResolveCombatBatch` handles the list naturally. Simplifies the model: one CombatTarget = one attack instance. |
| Q75 | **Scrap armour on severed limb — how is armour converted?** | **Converted to scrap objects (Q75).** Same pattern as ContainerDestructionService: same primary material, `IsScrap` flag, weight halved. | Armour items on severed limbs are converted to scrap using the established scrap pattern. Scrap remains on the PlacedObject (severed limb). Non-armour items (rings, amulets) survive intact (S16). SeveranceReport separates `WornItemsAsScrap` from `SurvivingItems`. |
| Q76 | **Severance bleed when SeveranceBleedRate is zero?** | **Skip bleed entirely (Q76).** If species definition sets `SeveranceBleedRate` to 0 for a body part type, no bleed spike is applied. | SeveranceService checks rate before applying bleed. `SeveranceReport.BleedRateApplied` = 0. No bleed spike object created. Enables constructs like golems (stone arm, no blood) or undead (no bleeding). SeveranceReport still returned with all other cascade outcomes. |
| Q77 | **CombatSource for self-inflicted damage?** | **Yes, CombatSource can represent self-inflicted combat (Q77).** AI needs special handling to prevent self-retaliation. | Reflected spells or self-damage use CombatSource where attacker = target. AI retaliation logic checks `CombatSource.Attacker == target` and skips retaliation. XP attribution skipped for self-damage. Combat log renders appropriately: "You hurt yourself with reflected fire." |
| Q78 | **EnvironmentalDamageService — damage source identification?** | **Dedicated EnvironmentalSource value object (Q78).** Carries DamageTypeName (e.g. "Lava", "Fall") for death log / UI attribution. Separate from CombatSource. | New `EnvironmentalSource` value object: `DamageTypeName` (string), optional `SourceDescription`. Used by death log: "You were killed by Lava." No attacker entity — environment is the source. XP attribution: no XP for environmental deaths. CombatSource remains combat-only; EnvironmentalSource is for non-combat damage. |
| Q79 | **Aimed strike hit chance modifier?** | **Yes — configurable accuracy penalty per body part (Q79).** Aiming at Head is harder than Torso. Applied as a modifier in the hit-chance calculation. | `ForcedHitLocation` on `CombatTarget` triggers an accuracy penalty from a per-body-part configuration. Smaller/harder-to-reach parts have higher penalty. Penalty is data-driven, not hard-coded. Pipeline applies the modifier during hit resolution. |
| Q80 | **Spell attacks and CombatTarget?** | **Spells use AttackDefinition like any other attack (Q80).** Spells have a chance to miss, so they flow through CombatTarget. Spell damage is NOT a separate path. | Spell attacks create a `CombatTarget` with the spell's `AttackDefinition`. Same hit-chance, armour resolution, wound pipeline applies. No special spell damage bypass. Spells that hit specific body parts use `ForcedHitLocation`. AoE spells create multiple `CombatTarget` entries via `ResolveCombatBatch`. |
| Q81 | **Scrap from severance — further processing?** | **Scrap is reprocessable (Q81).** Different materials may require different processing methods. All processed in the processing scene. Same processing path as container scrap (R7). | Severance scrap follows the same reprocessing path as container destruction scrap. `ScrapProcessingRecipe` auto-generated from material. Different materials may require different processing techniques (smelting for metal, etc.) but all happen in the processing scene for now. Recovery chain: armour -> scrap (50% weight) -> material (90% of scrap) = 45% total recovery. |
| Q82 | **AI response to self-inflicted damage?** | **No special behaviour (Q82).** Skip retaliation, process damage normally. No confused/dazed status from self-damage. | AI self-target guard (Q77) prevents self-retaliation. Beyond that, damage is processed normally through the pipeline. No special status effects or AI behaviour changes from self-inflicted damage. Keeps it simple. |
| Q83 | **EnvironmentalDamageService — tick vs instant?** | **Two separate methods (Q83).** `ApplyInstantDamage(...)` for one-shot damage (fall, spike trap). `ApplyOverTimeDamage(...)` with tick rate for sustained damage (poison, lava, drowning). | `EnvironmentalDamageService` has two methods: `ApplyInstantDamage(target, damagePacket, targetPart, EnvironmentalSource)` for single-application damage, and `ApplyOverTimeDamage(target, damagePacket, targetPart, EnvironmentalSource, tickRate)` for sustained damage with tick scheduling. Each tick calls `DamagePipelineService` with reduced `PipelineStepConfig`. `tickRate` is in GameSeconds between applications. |
| Q84 | **Aimed strike accuracy penalty — where does the data live?** | **On the BodyPartComponent definition (Q84).** Each body part type declares its aimed-strike difficulty. Smaller/harder-to-reach parts have higher penalty. | `BodyPartComponent` (or its type configuration in species definition) gains an `AimedStrikePenalty` field. Head = high penalty, Torso = low penalty, Finger = very high penalty. Data-driven per body part type, loaded from species definitions. Used by hit-chance calculation when `CombatTarget.ForcedHitLocation` is set. |
| Q85 | **Persist cause-of-death?** | **Yes, persist the damage source (Q85).** Useful for death screen, obituary, post-mortem review. | On creature death, the killing `CombatSource` or `EnvironmentalSource` is persisted as the cause of death. `DeathState` (or equivalent) gains a `CauseOfDeath` field that stores the source type and description. Enables death screen: "Killed by Orc Warrior (sword to the head)" or "Killed by Lava (level 3 pit)". Persisted with the creature's death data. |
| Q86 | **Spell AttackDefinition shape?** | **Deferred (Q86).** Spell system is separate future scope. Confirm pipeline works with spells, but defer shape design. | No action needed now. The pipeline already supports spells via `CombatTarget` with spell's `AttackDefinition` (Q80). The specific shape/structure of spell AttackDefinitions is deferred to when the spell system is designed. Pipeline architecture is spell-ready. |
| Q87 | **Environmental over-time tick lifecycle?** | **Deferred (Q87).** Implementation detail for when EnvironmentalDamageService is built. | Tick start/stop/pause lifecycle management is an implementation detail of `ApplyOverTimeDamage` (Q83). Deferred until EnvironmentalDamageService moves from placeholder to implementation. No design decisions needed now. |

---

## 5b. Follow-up Questions and Recommendations

Based on the resolved decisions above, these new questions and recommendations emerge:

### New Questions

| # | Question | Decision | Design Impact |
|---|----------|----------|---------------|
| Q11 | **Container destruction scrap model:** When a container is overloaded and destroyed, what is the "scrap version"? | **Scrap retains same primary material with a `IsScrap` flag. Weight halved.** Can be processed in the processing scene back into usable material, but processing loses another 10% weight. | `ContainerDestructionService` creates a `FloorObject` of category `Debris` with `IsScrap = true`, `MaterialId` = container's primary material, `Mass` = container mass * 0.5. Processing system needs a scrap-to-material recipe that yields 90% of scrap weight. |
| Q12 | **Hand slot count per species:** How many hand slots does each species get? | **Equal to number of hands the species has.** Species with no hands get zero slots and cannot hold anything. | `SpeciesDefinition` gains `int HandCount`. `CreatureEntity.HandSlots` list length = `HandCount`. A spider (0 hands) cannot pick up items at all. An octopoid (8 hands) gets 8 slots. |
| Q13 | **Decay timing:** How fast should each decay stage progress? | **Fresh to Rotten: 3 game-days. Rotten to Skeleton: 2 game-months.** Game time mimics real time but runs 10x faster during gameplay (configurable multiplier). No environmental factors affect decay yet. | Need a `GameTimeService` that tracks elapsed game time with a configurable speed multiplier (default 10x). `CorpseDecayService` uses game time, not real time. `CorpseSettings` updated to use game-day/game-month units. |
| Q14 | **Examine UI scope:** What information is shown when examining? | **Name, weight, material only** (for now). Scope depends on object type and can be expanded later. | `FloorObjectDetail` simplified to: `FullName`, `Weight`, `MaterialName`. No turn/time cost for examining. Future expansion per object type. |
| Q15 | **Nested container weight cascade:** Can you add items to a container while it is inside another container? | **No. A container must be taken out of its parent before you can add items to it.** When placed into a parent, its total weight at that moment is what the parent tracks. If that total weight exceeds the parent's limit, the parent breaks. | Simplifies nesting dramatically. No real-time weight cascade needed. `IContainer.TryAdd` rejects if the item being added is a container that is itself currently stored in another container. Weight is snapshot-at-insertion. Parent only breaks at the moment of insertion, not retroactively. |

### Recommendations

> **All recommendations R1–R5 confirmed and agreed.**

**R1 — Container Destruction Event Pipeline:** ✅ CONFIRMED
When a container is destroyed (overweight or damage), the system needs a well-defined sequence:
1. Mark container as destroyed (`LifecycleState.Destroyed` or equivalent)
2. Eject all contents — each becomes a `FloorObject` at the container's world position
3. Create a **scrap `FloorObject`** for the container remains — same material, `IsScrap = true`, weight = 50% of original (Q11)
4. If the destroyed container was nested inside another container, the parent container's weight/volume decreases
5. Notify the UI (inventory panel refresh, floor object rendering update)

**R2 — HandSlot as a Pseudo-Container:** ✅ CONFIRMED
- A `HandSlot` holds exactly 1 `EntityId` (either an equipped weapon/tool or a loose held item)
- A hand is "free" if not equipped AND not holding anything
- Hand count = species hand count from `SpeciesDefinition.HandCount` (Q12). No hands = cannot hold anything.
- `Equipment` manages equipped items in hand slots; a separate `HeldItems` collection tracks non-equipped held items
- Pickup logic: "put it in a hand" is the fallback if no container has space

**R3 — Corpse Decay Configuration:** ✅ CONFIRMED (updated with Q13 timings)
Recommended settings structure:
```
CorpseSettings
    bool CanCorpsesRot = false               (master toggle)
    float FreshToRottenGameDays = 3.0        (3 game-days, Q13)
    float RottenToSkeletonGameDays = 60.0    (2 game-months = ~60 game-days, Q13)
    bool EnvironmentAffectsDecay = false     (future flag, not yet)
```
Decay uses **game time** from `GameTimeService`, not real-world time.

**R4 — Nesting Depth Validation:** ✅ CONFIRMED (simplified by Q15)
The hard limit of 10 is validated on `TryAdd`. However, Q15 simplifies this significantly:
- **You cannot add items to a container while it is inside another container.** It must be taken out first.
- This means nesting depth only increases by placing a container into another container, never by adding items to a nested container.
- Weight is snapshot-at-insertion: the parent records the total weight of the child container at the moment it was placed in.
- Parent can only break at the moment of insertion (if the child's weight exceeds the parent's limit), not retroactively.
- Depth validation: `TryAdd` rejects if the item being added is itself currently stored in another container.

**R5 — FloorExamineService as Read-Only Hydration:** ✅ CONFIRMED (scoped by Q14)
- `FloorExamineService.Examine(FloorObject)` returns a `FloorObjectDetail` value object
- **Initial scope (Q14):** name, weight, material only. No turn/time cost.
- The detail is computed on demand and discarded after the UI closes
- Future expansion: per-object-type detail can be added without changing the interface

### New Recommendations

**R6 — GameTime System:** ✅ CONFIRMED
A new `GameTimeService` is required (Q13). This is a foundational cross-cutting concern:
```
GameTimeService
    double TotalGameSeconds             (accumulated game time since world creation)
    double GameTimeMultiplier = 10.0    (configurable, default 10x real time)
    double DeltaGameTime                (last frame's game-time delta = realDelta * multiplier)

    double GameDayLengthRealSeconds = 8640  (one game-day = 24 game-hours = 86400 game-seconds / 10x = 8640 real seconds = 2.4 real hours)

    Helper methods:
        double ToGameDays(double gameSeconds)
        double ToGameMonths(double gameSeconds)   (1 game-month = 30 game-days)
        bool HasElapsed(double startGameSeconds, double durationGameDays)
```
This service must be injected into `CorpseDecayService` and any future time-dependent system. It should be persisted in save files so game time resumes correctly.

**R7 — Scrap Material Processing:** ✅ CONFIRMED
When a container is destroyed (Q11), the scrap item needs a processing path:
- Scrap `FloorObject` has `IsScrap = true`, primary material matches the destroyed container
- In the processing scene, a scrap item can be processed back into raw material
- Processing yield: **90% of scrap weight** (so a 10kg bag becomes 5kg scrap, which processes into 4.5kg of material)
- This creates a chain: Container (10kg) -> Scrap (5kg) -> Material (4.5kg) — total 55% recovery
- The processing recipe should be auto-generated from the scrap's material, not manually defined per item

### Follow-up Questions

| # | Question | Decision | Design Impact |
|---|----------|----------|---------------|
| Q16 | **Game time persistence:** When the player saves and reloads, does `GameTimeService.TotalGameSeconds` simply resume where it left off, or should any "offline time" be accounted for? | **Resume where it left off.** No offline time accumulation. Game time only advances while the game is running. | `TotalGameSeconds` is persisted in `SaveGameDocument` and restored on load. No calculation of elapsed real time between sessions. Simple save/restore. |
| Q17 | **Scrap visual:** What does a scrap item look like on the floor? A generic "scrap pile" sprite, or a damaged version of the original container sprite? | **Small red X overlay** on the item if no scrap-specific graphic exists. Proper scrap graphics needed long-term. | Renderer checks `IsScrap` on `FloorObject`. If true and no scrap sprite exists, draw base sprite + red X overlay. Future: dedicated scrap sprites per material/item type. |
| Q18 | **Handless creature interaction:** If a species has 0 hands (e.g. spider), can it interact with floor objects at all (examine, push)? Or is it completely unable to manipulate objects? | **Cannot interact at all.** No hands = no picking up, no equipping. Must take the item out of the container first, then equip it. | Pickup service and equipment service both gate on `HandSlots.Count > 0`. Zero-hand species are pure combat/AI entities with no item manipulation. |
| Q19 | **Examine expansion trigger:** What would trigger expanding examine beyond name/weight/material? | **Specific feature requirement.** Expand as needed per gameplay feature (e.g. appraisal skill, crafting inspection), not speculatively. | `FloorObjectDetail` starts minimal. Each new feature that needs more detail adds properties and a corresponding hydration path. No speculative fields. |

### Persistence Recommendations (from Section 3.8 review)

**R8 — Keep Split Persistence, Not Unified PlacedObjectDto:** ✅ CONFIRMED
The `PlacedObject` is a runtime proxy. In persistence, keep the current split pattern:
- Items in `items.json` (referenced by ID from `DroppedItemEntityDto` which stores position)
- Resource chunks inline in `CelestialBodyStateDto`
- Dead creatures as `MonsterInstanceDto` with `IsDead = true` in the `Monsters` list
- Placed furniture (AssembledItem with `IsPlaceable`) saves as `ItemDto` with `IsPlaceable = true` in `items.json`
- Scrap from destroyed containers as `ScrapPlacedObjectDto` in `CelestialBodyStateDto` (Q20, Q24)
- `PlacedObject` is reconstituted at load time by scanning all these sources

> **Clarification (user concern):** This does **NOT** mean placed objects are not saved. Every object on the floor IS persisted — dropped items have `DroppedItemEntityDto` (with position + ItemId), resource chunks have `ResourceChunkEntityDto`, dead creatures stay in the `Monsters` list, and scrap has `ScrapPlacedObjectDto`. The "split" means each type is saved in its own appropriate typed list rather than a single monolithic `PlacedObjectDto`. At load time, the `PlacedObject` runtime proxies are reconstituted by scanning all these lists for world-positioned entities.

> **UPDATE (Q28):** `FurnitureEntityDto` is eliminated. Furniture saves as `ItemDto` with `IsPlaceable = true` in `items.json`, referencing container fields (Compartments, ContainedItemIds). No separate furniture DTO needed.

**R9 — Container-Item Relationship via ContainedItemIds:** ✅ CONFIRMED
Each container DTO stores a `List<string> ContainedItemIds`. On load, build the containment tree by matching IDs. Avoids circular references, works with existing flat list pattern.

**R10 — Scrap Persistence Strategy:** ✅ CONFIRMED
Scrap from destroyed containers (wearable or placed) stays as `ItemDto` with `IsScrap = true`. Scrap from non-item origins (e.g., pure environmental debris) uses a lightweight `ScrapPlacedObjectDto` in a new list on `CelestialBodyStateDto` (Q20, Q24). Scrap items on the floor auto-cleanup after 1 game-day (Q23).

> **UPDATE (Q28):** With FurnitureEntity eliminated, ALL container scrap (whether from a worn backpack or a placed chest) comes from `AssembledItem` destruction. Scrap saves as `ItemDto` with `IsScrap = true`. The `ScrapPlacedObjectDto` list is reserved for non-item scrap origins only.

### Follow-up Questions (Persistence)

| # | Question | Decision | Design Impact |
|---|----------|----------|---------------|
| Q20 | **Furniture scrap persistence format:** When furniture is destroyed and becomes scrap, should the scrap be stored as (a) a new `ScrapFloorObjectDto` in a new list on `CelestialBodyStateDto`, (b) an entry in the existing `ResourceChunks` list with an `IsScrap` flag, or (c) a new `ItemDto` in `items.json` even though furniture isn't normally an item? | **(a) New `ScrapFloorObjectDto` list on `CelestialBodyStateDto`.** Cleanest separation — furniture scrap is its own concept, not overloading resource chunks or items. | `CelestialBodyStateDto` gains `List<ScrapFloorObjectDto> ScrapItems`. `ScrapFloorObjectDto` contains: position, MaterialId, Mass, double GameSecondsCreated (for cleanup timer). Scrap from wearable containers stays as `ItemDto` with `IsScrap = true` in `items.json` + `DroppedItemEntityDto` for position. |
| Q21 | **InventoryDto restructure:** Currently `InventoryDto` is a flat `{ ItemIds, Materials, ResourceChunks }` on the character. With storage-on-containers, should this be (a) removed entirely (all items live in container DTOs), (b) kept as a "loose items" bag for things in hands, or (c) split into `HandHeldItemIds` + `ContainerBindings`? | **(a) Remove `InventoryDto` entirely.** All items live in container DTOs. Hand-held items are tracked by `HandSlotDto`. | `CharacterDto.Inventory` is eliminated. Items are owned by: (1) `HandSlotDto.EquippedItemId` / `HandSlotDto.HeldItemId` for hand-held items, (2) `WearableContainer` DTOs via `ContainedItemIds` for stored items. Materials and ResourceChunks need a new home — either as proper items or as fields on an equipped processing container. |
| Q22 | **Save file structure:** Currently everything is in one `savegame.json`. With potentially many container-item relationships and more entities, should the save be split? | **Split.** Separate files for different concerns. | Save split into at least: `savegame-session.json` (player position, config, TotalGameSeconds, active character ID) and `savegame-world.json` (CelestialBodyStates with all entity lists). `DesktopStorageClient` gains new SemaphoreSlim gates for each file. Atomic save = write both files, or use a write-then-rename pattern for consistency. |
| Q23 | **Scrap auto-cleanup:** Should scrap items on the floor eventually despawn or persist forever? | **Cleanup after 1 game-day.** Scrap items despawn from the floor after 1 game-day of game time has elapsed. | `ScrapFloorObjectDto` stores `GameSecondsCreated`. A `ScrapCleanupService` runs periodically, removing scrap where `GameTimeService.TotalGameSeconds - GameSecondsCreated > 86400` (1 game-day = 86400 game-seconds). Wearable container scrap (`ItemDto` with `IsScrap`) also needs a creation timestamp for the same cleanup. `DroppedItemEntityDto` may need a `GameSecondsDropped` field, or scrap items get a `GameSecondsCreated` field on `ItemDto`. |

### Body Damage & Equipment Recommendations (Q24-Q48, R11-R21)

> **All recommendations R11–R21 confirmed and agreed.**

**R11 — Organ System as Child Body Parts:** ✅ CONFIRMED
Organs are modelled as child `BodyPartComponent` instances inside a parent body part:
- `BodyPartComponent.ParentBodyPartId` — links organ to its containing body part (e.g., brain inside skull)
- `BodyPartComponent.ChildOrganIds` — list of organ IDs contained within this body part
- `OrganDefinition` per species: `OrganType`, `Count` (species-defined, e.g., 2 hearts), `IsVital`, `DeathTimerSeconds`, `SpecialAbilityId` (nullable)
- Species may lack certain organs entirely or have unique custom organs (fire gland, venom sac)
- Organs are targetable via wound-depth probability rolls during combat (Q36, Q44)

**R12 — Data-Driven Injury Effects:** ✅ CONFIRMED
Injury effects are not hard-coded per body part. Instead, `InjuryEffectDefinition` is a data-driven table:
```
InjuryEffectDefinition
    string OrganType / BodyPartType       (what was damaged)
    string EffectType                     (bleed, paralysis, blindness, explosion, etc.)
    WoundSeverity MinSeverity             (minimum wound severity to trigger)
    float Probability                     (chance of effect at given severity)
    bool IsImmediate                      (instant vs over-time)
    float DurationGameSeconds             (0 for instant, >0 for timed effects)
    string SpeciesFilter                  (null = universal, otherwise species-specific)
```
This allows species-specific effects: a dragon's fire gland exploding on critical damage, a spider's venom sac leaking acid, etc.

**R13 — Death Timer Per Vital Organ:** ✅ CONFIRMED, UPDATED (Q54)
When a vital organ is destroyed, a `DeathTimer` begins:
- Timer duration from `OrganDefinition.DeathTimerSeconds`
- Multiple vital organs can have independent timers
- Shortest active timer determines remaining survival time
- **DEFERRED (Q54):** Healing or magical intervention to pause/remove timers is FUTURE SCOPE
- For now, death timers run to completion once started — no healing system yet
- Brain destruction = instant death (0-second timer)
- Heart destruction = minutes to survive (configurable per species)

**R14 — Wound Depth Penetration Model:** ✅ CONFIRMED
A new `WoundDepthService` determines how deep a wound penetrates:
- Input: weapon damage, weapon type, tissue layers at hit location, armour remaining after resolution
- Weapon type modifiers: piercing weapons (spear, arrow) get penetration bonus; slashing weapons (sword) get penalty (Q44)
- Penetration rolls against tissue layers: Skin -> Flesh -> Bone -> Organ cavity
- Deeper penetration = higher chance of organ damage
- `TissueDepthService` resolves tissue hardness using material mappings (Q4)

**R15 — Armour Degradation to Scrap:** ✅ CONFIRMED
Armour follows the same destruction model as containers:
- Each `ArmourPartCoverage` entry has durability
- Damage reduces durability of the specific armour part covering the hit body part
- When durability reaches zero, that armour part is destroyed
- Destroyed armour part becomes scrap (same model as container scrap — material, mass, IsScrap)
- For `Inseparable` equip mode items: destroyed part creates scrap but remaining armour stays wearable with gap (Q43)

**R16 — EquipMode Lifecycle Rules:** ✅ CONFIRMED
Three equip modes with distinct behaviour (Q43):
1. **Individual** — each part equipped/unequipped independently. No linkage between parts.
2. **Separable** — linked suit can be disassembled into individual parts. Each part equippable solo. Re-assembly possible if all parts present.
3. **Inseparable** — single piece that cannot be separated without breaking. Composed of parts for damage tracking only. If a part is destroyed (e.g., arm section ripped off magic cloth), the item remains wearable but has a coverage gap at the missing part.

**R17 — PlacedObject Deferred Content:** ✅ CONFIRMED
Dungeon-generated containers use lazy hydration (Q42):
- `PlacedObject.IsDeferredContent = true` at generation time
- Container appears in the world but has no contents yet
- On first player interaction (open/examine), contents are randomly generated
- After hydration, `IsDeferredContent` is set to false and contents are persisted normally
- Reduces memory footprint during dungeon generation (many containers, few opened)

**R18 — DamagePipelineService Orchestration:** ✅ CONFIRMED
The 9-step combat damage pipeline (Section 3.9) is orchestrated by a single `DamagePipelineService`:
1. `HitLocationService` — volume-weighted body part selection (existing)
2. `ArmourResolutionService` — resolve worn armour at hit location, reduce damage, degrade armour
3. `WoundService` — apply wound severity to body part (existing, called by pipeline)
4. `TissueDepthService` — resolve tissue hardness at wound depth
5. `WoundDepthService` — determine penetration depth, check organ hits (R14)
6. Organ damage application — reduce organ health if penetrated
7. `InjuryEffectService` — apply data-driven injury effects (R12)
8. `CriticalInjuryService` — check for critical thresholds, start death timers (R13)
9. `BleedService` — update bleed rates (existing)

**R19 — Per-Finger Ring Configuration:** ✅ CONFIRMED
Ring equipment is per-finger, not per-hand (Q47):
- Each finger is a `BodyPartComponent` (type: Finger)
- `BodyPartWearCapability` for finger includes `int MaxRings`
- Species with long fingers may allow 2+ rings per finger
- Ring is a wearable item targeting finger body parts
- `EquipService` validates ring count per finger against `MaxRings`

**R20 — Weapon-Type Penetration Modifiers:** ✅ CONFIRMED
Weapon type affects wound depth penetration (Q44):
- Piercing weapons (spear, arrow, dagger thrust): bonus to depth rolls
- Slashing weapons (sword swing, axe): penalty to depth rolls
- Blunt weapons (mace, hammer): bonus to bone damage, penalty to soft tissue penetration
- Modifiers are data-driven per weapon type definition
- Integrated into `WoundDepthService` penetration calculation

**R21 — Species-Driven Equipment Configuration:** ✅ CONFIRMED, UPDATED (Q55)
All wear/hold capabilities are data-driven per species (Q48):
- `BodyPartWearCapability` loaded from species definition data
- Defines per body part type: `MaxWearSlots` (total layer capacity), `CanWear`, `CanHold`, `MaxRings`
- **NOTE (Q55):** `BodyPartWearCapability` no longer specifies `MaterialCategoryGroup` — the material itself determines slot consumption
- Species with unusual anatomy get custom configurations (many-armed creatures, tail-equipped species)
- No hard-coded equipment assumptions in service layer
- `EquipService` queries capabilities at runtime from species data

### Further Recommendations (Q49-Q55, R22-R25)

> **All suggestions S1-S4 confirmed and adopted as R22-R25.**

**R22 — SpeciesDefinitionService (S1):** ✅ CONFIRMED
A dedicated `SpeciesDefinitionService` loads and caches species definition data:
- One JSON file per species in `species/{speciesId}.json` (Q49)
- Contains: body part configurations, organ definitions, hand count, wear capabilities, initial equipment loadouts
- DataAccess layer handles file loading; Core layer consumes via `ISpeciesDefinitionProvider` interface
- Cached after first load per species ID — species data is read-only reference data
- Replaces scattered species-dependent hard-coded logic with a single data source

**R23 — DamageReport Value Object (S2):** ✅ CONFIRMED
`DamagePipelineService.ResolveDamage` returns a `DamageReport` value object:
- Captures outcomes from all 9 pipeline steps: hit location, armour damage, wound severity, penetration depth, organ hits, injury effects, death timers
- Enables: combat log display (what happened in each step), damage preview UI, unit testing of pipeline behaviour
- Immutable value object — created by pipeline, consumed by UI/logging/tests
- Replaces previous `DamageResult` return type with richer structured data

**R24 — ItemPartId on ArmourPartCoverage (S3):** ✅ CONFIRMED
`ArmourPartCoverage` gains `EntityId ItemPartId` referencing the owning armour part:
- Allows checking if the specific armour part providing coverage is intact
- Critical for Inseparable items: if the covering part is destroyed, that body part loses armour protection but the rest of the item stays wearable (Q53)
- `ArmourResolutionService` uses `ItemPartId` to look up the part's current durability
- Links coverage entries to specific physical parts for accurate damage tracking

**R25 — DeferredContentGeneratorRegistry (S4):** ✅ CONFIRMED
A registry pattern for deferred content hydration:
- Maps container type (string) to `IDeferredContentGenerator` implementation
- `PlacedExamineService` delegates to this registry when opening `IsDeferredContent` containers
- Each container type (dungeon chest, backpack, barrel, etc.) registers its own generator at startup
- Generators produce context-appropriate contents (dungeon level, difficulty, loot tables)
- Extensible: new container types can be added without modifying the examine service
- After generation, `IsDeferredContent` is set to false and contents persist normally (Q50)

### Further Recommendations (Q56-Q60, R26-R28)

> **All suggestions S5-S7 confirmed and adopted as R26-R28.**

**R26 — Equip-Order Constraint (S5):** ✅ CONFIRMED, **UPDATED (Q61, S10)**
Items must be equipped innermost-layer-first to enforce physical layering:
- LightLayer materials (cloth/fur/silk, cost 1, LayerOrder 1) must be equipped before MediumLayer (leather/wood, cost 2, LayerOrder 2)
- MediumLayer must be equipped before HeavyLayer (metal/stone/crystal/bone, cost 3, LayerOrder 3)
- `EquipService` rejects equip attempts that would violate layer ordering
- Uses `MaterialCategoryGroup.LayerOrder` integer for comparison (S10) — no hard-coded group checks
- Simplifies validation: check remaining slots AND check that no lighter-layer item would be placed outside a heavier one
- Natural physical model: you put on a cloth shirt, then leather vest, then metal breastplate — not the reverse
- **Unequip works in strict reverse order (Q61):** outermost (highest LayerOrder) must be removed first
- **No auto-cascade (Q61):** player must manually remove in correct order
- **Severance bypasses unequip-order** — physical destruction overrides ordering
- Symmetric: equip inner-first, unequip outer-first

**R27 — SpeciesDefinitionService Coherence Validation (S6):** ✅ CONFIRMED
On load, `SpeciesDefinitionService` validates organ/body-part coherence:
- All `ParentBodyPartId` references in organ definitions must point to body parts that exist in the same species definition
- All `ChildOrganIds` references must correspond to organs defined in the same species
- Fail fast with a descriptive error message identifying the invalid reference
- Catches data authoring errors early — before any gameplay uses corrupted species data
- Does NOT perform JSON schema validation (Q56) — only structural reference integrity

**R28 — DamageReport Armour-Break Events (S7):** ✅ CONFIRMED, **UPDATED (Q62, S9)**
`DamageReport` explicitly includes armour-break events:
- New `List<ArmourBreakEntry> ArmourBreaks` field
- Each `ArmourBreakEntry` contains: `ItemPartId`, `MaterialId`, `ScrapMass`, `BodyPartExposed`
- Feeds combat log directly: "Your iron gauntlet shatters!" without UI needing to diff before/after state
- **Pipeline is report-only (Q62, S9):** scrap creation from armour break is captured in the report but NOT acted on by the pipeline
- **CombatOutcomeProcessor (S9) consumes ArmourBreaks** to create scrap PlacedObjects, update equipment, fire UI events
- Works with both Separable and Inseparable equip modes — Inseparable items record the part break but remain wearable with coverage gap

### Further Recommendations (Q61-Q64, R29-R31)

> **All suggestions S8-S10 confirmed and adopted as R29-R31.**

**R29 — Configurable MaxWearSlots per Species/Body Part (S8):** ✅ CONFIRMED
`MaxWearSlots` is a configurable field on `BodyPartWearCapability`, not a universal constant:
- Default value is 6 (unchanged from Q59 design intent)
- Each species definition can override `MaxWearSlots` for any body part type
- Larger creatures have more layering capacity (dragon torso = 9)
- Smaller creatures have less layering capacity (fairy arm = 3)
- Species JSON files specify the override value; absent = default 6
- All slot-consumption math (LightLayer=1, MediumLayer=2, HeavyLayer=3) remains unchanged
- Only the total capacity varies per species/body part

**R30 — CombatOutcomeProcessor Separation of Concerns (S9):** ✅ CONFIRMED
`DamagePipelineService` is a **pure calculation pipeline** returning `DamageReport`:
- Pipeline does NOT create scrap, update equipment, or fire UI events
- New `CombatOutcomeProcessor` service consumes the `DamageReport` and performs all side effects:
  1. Applies armour durability changes
  2. Creates scrap PlacedObjects from `ArmourBreakEntry` list
  3. Updates worn item lists on body parts
  4. Applies wound states and injury effects
  5. Starts death timers
  6. Fires UI events (combat log, health bars, armour break notifications)
- Pipeline is testable in isolation as a pure function: input (target + attack) -> output (report)
- `CombatOutcomeProcessor` is testable with mock `DamageReport` objects
- Clean separation: calculation vs side effects

**R31 — LayerOrder on MaterialCategoryGroup (S10):** ✅ CONFIRMED
`MaterialCategoryGroup` gains an `int LayerOrder` field for data-driven equip/unequip ordering:
- LightLayer = LayerOrder 1, MediumLayer = LayerOrder 2, HeavyLayer = LayerOrder 3
- `EquipService` compares `LayerOrder` integers instead of hard-coded group name checks
- Equip: must equip lower `LayerOrder` first (innermost)
- Unequip: must remove higher `LayerOrder` first (outermost) (Q61)
- Scales with new groups: e.g. future `UltraHeavyLayer` could be LayerOrder 4
- Eliminates need for EquipService to "know" group names — purely data-driven ordering

### Further Recommendations (Q65-Q68, R32-R33)

> **All suggestions S11-S12 confirmed and adopted as R32-R33.**

**R32 — SeveranceService for Cascade Effects (S11):** ✅ CONFIRMED
Body part severance has complex cascading effects that warrant a dedicated service:
- `SeveranceService.ProcessSeverance(target, severedPart)` handles all severance consequences
- Called by `CombatOutcomeProcessor` when `DamageReport.WoundSeverity = Severed`
- Worn item detachment: bypasses unequip-order (Q61) — physical destruction overrides layer ordering
  - Separable: parts below sever point detach with limb, parts above stay (Q39)
  - Inseparable: severing rips item — severed section detaches, remainder damaged (Q43)
- Child organ destruction: cascades through ChildOrganIds, each organ triggers its own consequences
- Bleed rate spike: severed limbs produce significantly higher bleed than deep wounds
- Severed limb becomes PlacedObject (Category: BodyPart) with attached worn items still on it
- Prevents CombatOutcomeProcessor from becoming a god class — severance logic is isolated and testable

**R33 — CombatService as Combat Orchestrator (S12):** ✅ CONFIRMED
A thin `CombatService` orchestrator owns the full combat resolution flow:
- Single entry point: AI, player actions, traps, environmental damage all call `CombatService`
- Single-hit flow: `pipeline.ResolveDamage -> processor.ProcessOutcome -> pool.Return`
- Batch flow (Q66): `collect reports -> processor.ProcessBatch -> return all to pool`
- Manages DamageReport pool lifecycle (acquire inside pipeline, return after processing)
- Callers do not need to know about pipeline/processor/pool internals
- Completes the 4-service combat architecture: CombatService (orchestrator) -> DamagePipelineService (calculation) -> CombatOutcomeProcessor (mutation) -> SeveranceService (cascade)

### Further Recommendations (Q69-Q72, R34-R35)

> **All suggestions S13-S14 confirmed and adopted as R34-R35.**

**R34 — CombatSource Parameter for Attribution (S13):** ✅ CONFIRMED
`CombatService` accepts a `CombatSource` parameter on all resolution methods:
- `CombatSource` identifies the attacker: creature, trap, or environmental combat source (e.g. spike pit)
- Enables combat log attribution: "The goblin hits you" vs "You step on a spike trap"
- Enables AI retaliation targeting: creature knows WHO attacked it
- Enables experience/kill attribution: track which entity dealt the killing blow
- Enables different UI presentation per source type (creature attack vs trap trigger)
- `CombatOutcomeProcessor` receives `CombatSource` and uses it when firing UI events
- Without this, callers would need to fire their own attribution events, fragmenting the combat log

**R35 — SeveranceReport Value Object (S14):** ✅ CONFIRMED
`SeveranceService.ProcessSeverance` returns a `SeveranceReport` value object:
- Captures: which organs were destroyed, which items detached (now scrap), bleed spike magnitude, PlacedObject created
- Returned to `CombatOutcomeProcessor` so severance outcomes can be included in the UI event batch (Q66)
- Keeps the "mutation returns data, caller fires events" pattern consistent with DamageReport
- `CombatOutcomeProcessor` uses SeveranceReport for severance-specific combat log entries
- In batch mode, all SeveranceReports are collected and consolidated with other UI events

### Further Recommendations (Q73-Q77, R36-R38)

> **All suggestions S15-S17 confirmed and adopted as R36-R38.**

**R36 — CombatTarget Value Object (S15):** ✅ CONFIRMED
`CombatTarget` is a lightweight value object used by `CombatService.ResolveCombatBatch`:
- Structure: `{ CreatureEntity Target, AttackDefinition Attack, BodyPartComponent? ForcedHitLocation }`
- One `CombatTarget` = one attack instance against one creature
- Multiple entries for the same creature represent multiple attacks (Q74, e.g. dual-wielding = 2 entries)
- Optional `ForcedHitLocation` overrides `HitLocationService` random selection for aimed strikes
- Enables targeted attacking: "attack the left arm" — `ForcedHitLocation` = left arm body part
- When `ForcedHitLocation` is null, `HitLocationService` selects randomly as normal
- For single-hit `ResolveCombat`, parameters are passed directly (no CombatTarget wrapper needed)

**R37 — SeveranceReport WornItemsAsScrap / SurvivingItems Split (S16):** ✅ CONFIRMED
`SeveranceReport` separates scrap from surviving items:
- `List<ScrapEntry> WornItemsAsScrap` — armour items converted to scrap using the ContainerDestructionService pattern (Q75): same material, `IsScrap`, weight halved
- `List<WornItemSurvivedEntry> SurvivingItems` — non-armour items (rings, amulets) that survive severance intact
- `CombatOutcomeProcessor` routes scrap to `ScrapCleanupService` for auto-cleanup (Q23)
- Surviving items remain on the PlacedObject's contents — player retrieves them with the limb
- Clearer than a single `ItemsDetached` list that mixes destroyed and intact items

**R38 — EnvironmentalDamageService Placeholder (S17):** ✅ CONFIRMED, **UPDATED (Q78, Q83)**
Reserved service name and interface concept for future non-combat damage:
- Prevents CombatService scope creep (Q70) by making the boundary visible in the design
- Will call `DamagePipelineService` with reduced `PipelineStepConfig` (Q73): skip HitLocation, skip ArmourResolution
- Expected damage types: fall damage, poison ticks, lava, drowning, environmental hazards
- **Two methods (Q83):** `ApplyInstantDamage(target, damagePacket, targetPart, EnvironmentalSource)` for one-shot damage (fall, spike trap), and `ApplyOverTimeDamage(target, damagePacket, targetPart, EnvironmentalSource, tickRate)` for sustained damage (poison, lava, drowning). `tickRate` is GameSeconds between applications. Each tick calls `DamagePipelineService`.
- **Uses EnvironmentalSource (Q78):** dedicated value object for non-combat damage attribution — `DamageTypeName` (e.g. "Lava", "Fall"), optional `SourceDescription`. Separate from CombatSource to keep CombatSource combat-only. No attacker entity. No XP awarded for environmental deaths.
- Migration table row reserved — no implementation until non-combat damage is in scope
- Keeps the 4-service combat architecture focused on combat; environmental damage is a separate entry point

### Identified Gaps (Body Damage & Equipment Integration)

| # | Gap | Current State | Required State | Severity | Notes |
|---|-----|--------------|----------------|----------|-------|
| G1 | **Internal organs not modelled** | `BodyPartComponent` has external types only. No organ containment, no organ targeting. | Organs as child body parts with `ParentBodyPartId`/`ChildOrganIds`. `OrganDefinition` per species with count, vital flag, death timer. | **High** | Foundation for meaningful combat — without organs, wounds have no deep consequences. |
| G2 | **Armour system minimal** | `Equipment` class with `EquipmentSlot` enum. No per-body-part armour, no coverage, no degradation. | Body-part-based equipment via `BodyPartComponent.WornItems`. `ArmourPartCoverage` per worn item. Durability per armour part. Degradation to scrap. | **High** | Current equipment is a placeholder. Entire system needs overhaul for body-part binding. |
| G3 | **Injury effects not implemented** | `WoundSeverity` enum exists but no downstream effects (paralysis, blindness, etc.). | `InjuryEffectService` with data-driven `InjuryEffectDefinition`. Both immediate and over-time effects. Species-specific effects supported. | **High** | Wounds currently have no gameplay consequence beyond damage numbers. |
| G4 | **Death conditions incomplete** | `DeathState` has basic `IsDead`. No organ-based death, no death timers. | Per-vital-organ `DeathTimer`. Brain = instant death. Heart = timed death. Multiple concurrent timers. Shortest timer wins. | **Medium** | Current death is binary. Need gradual death with intervention window. |
| G5 | **No damage pipeline** | Damage is applied directly. No armour resolution, no tissue depth, no wound depth, no organ targeting. | Full 9-step `DamagePipelineService` chain: HitLocation -> Armour -> Wound -> Tissue -> Depth -> Organ -> Effects -> Critical -> Bleed. | **High** | Most critical gap. Without the pipeline, combat is simplistic hit-subtract-HP. |
| G6 | **Armour degradation has no scrap path** | No concept of armour wearing out or becoming scrap. | Armour durability per `ArmourPartCoverage` entry. Zero durability = part destroyed = scrap. Inseparable items lose coverage at destroyed part but remain wearable. | **Medium** | Links armour lifecycle to existing scrap/material processing system (R7, R15). |
| G7 | **EquipmentSlot enum too rigid** | Hard-coded `EquipmentSlot` enum (Head, Chest, Legs, etc.). Cannot handle arbitrary body types. | `EquipmentSlot` retired. Equipment binds to `BodyPartComponent` instances via `WornItemEntry`. Data-driven `BodyPartWearCapability` per species. | **High** | Current enum cannot support multi-species equipment. Must be replaced by body-part binding. |

---

## 6. Architecture Diagram

See: [diagram-proposed-hierarchy-rethink.md](./diagrams/diagram-proposed-hierarchy-rethink.md)

---

## 7. Summary

Your instinct to unify the object model around composition is correct. The key architectural principles this analysis recommends, now refined with all confirmed decisions (Q1-Q87, R1-R38, S1-S17, G1-G7):

1. **Components are the atoms** — `PhysicalBase -> ComponentObject -> BodyPartComponent / ItemPartComponent` stays
2. **Composites aggregate components** — `IComposite<T>` unifies creatures and items
3. **Containers use volume + weight** — `IContainer` tracks `MaxVolume`, `MaxWeight`. Overweight destroys the container and creates scrap (Q1)
4. **Destroyed containers become scrap** — same material, `IsScrap` flag, weight halved. Scrap can be processed back into material at 90% yield. Red X overlay for visual (Q11, Q17)
5. **FurnitureEntity eliminated — everything is AssembledItem** — furniture is `AssembledItem` with `IsPlaceable = true`. Container capability from parts (Compartments). No separate FurnitureEntity class. `FurnitureEntityDto` eliminated. (Q25, Q28)
6. **Hands are the only built-in carrying** — no pockets. Hand count = species hand count. Species with 0 hands cannot hold anything or interact with items. Each hand holds one item (equipped or loose, not both) (Q5, Q12, Q18)
7. **Containers nest up to depth 10** — Chest -> Backpack -> Pouch is the natural use case. **Cannot modify nested containers** — must take out first. Weight is snapshot-at-insertion. (Q6, Q15)
8. **Corpses are dead creatures** — no separate entity, progressive dismemberment works naturally
9. **Corpses decay: Fresh -> Rotten -> Skeleton** — Fresh to Rotten in 3 game-days, Rotten to Skeleton in 2 game-months. Gated behind `CanCorpsesRot` setting (Q9, Q13)
10. **Game time system** — `GameTimeService` tracks game time at configurable multiplier (default 10x real time). Resumes on load, no offline time. Foundation for all time-dependent systems (Q13, Q16)
11. **Tissues map to materials** — `BodyPartTissue` values each resolve to a `MaterialDef` for damage calculations (Q4)
12. **Placed objects are lightweight proxies** — `PlacedObject` (renamed from FloorObject, Q24) with location context, not subclassed by location
13. **Placed objects can be examined** — shows name, weight, material. Read-only, no turn cost. Feature-driven expansion only (Q10, Q14, Q19, Q24)
14. **Multi-material is deferred** — purity-as-proxy is sufficient for now, architecture supports future addition (Q3)
15. **Interfaces over inheritance** — `IIdentifiable`, `IWorldPresence`, `IComposite`, `IContainer`, `IDamageable` compose behaviour instead of deep class hierarchies
16. **Clean break on saves** — no backward compatibility needed (Q7)
17. **Persistence uses split storage, not unified PlacedObjectDto** — items in `items.json`, resource chunks inline, dead creatures as monsters with `IsDead`, scrap as `ScrapPlacedObjectDto`. `PlacedObject` is a runtime proxy reconstituted at load time. Everything on the floor IS saved in typed lists. (R8, Q24)
18. **Container-item relationships via ContainedItemIds** — each container DTO stores its content IDs. Nesting is implicit. Single source of truth for "what is in what" (R9)
19. **All container scrap saves as ItemDto with IsScrap** — with FurnitureEntity eliminated, all container scrap comes from AssembledItem destruction. `ScrapPlacedObjectDto` reserved for non-item debris only. (R10, Q28)
20. **DTOs evolve with the domain** — `MonsterInstanceDto` gains death/decay fields, `ItemDto` gains container fields + `IsScrap`, `CharacterDto` gains `HandSlotDto[]`, `CorpseEntityDto` and `InventoryDto` removed entirely. `FurnitureEntityDto` eliminated. All changes are additive or structural — no migration code needed (Q7, Q28)
21. **No InventoryDto — containers own items** — `CharacterDto.Inventory` eliminated (Q21). Items are owned by container AssembledItems via `ContainedItemIds`. Hand-held items tracked by `HandSlotDto`. Materials/ResourceChunks need a new home.
22. **Split save files** — `savegame-session.json` (player position, config, TotalGameSeconds) and `savegame-world.json` (CelestialBodyStates). Atomic save pattern with write-then-rename (Q22)
23. **Scrap auto-cleanup after 1 game-day** — `ScrapCleanupService` removes scrap from the floor after 86400 game-seconds. Both scrap types track `GameSecondsCreated` (Q23)
24. **Persistence files are typed lists, not unified** — each entity type has its own DTO and list. `PlacedObject` is assembled at load by scanning all world-positioned entity lists. No monolithic placed-object DTO. (R8, Q20, Q24)
25. **EquipmentSlot enum retired — equipment binds to body parts** — `BodyPartComponent.WornItems` replaces abstract slot system. Each body part instance tracks what is worn on it via `WornItemEntry`. Data-driven `BodyPartWearCapability` per species defines what can be worn where. (Q32, Q48, G7)
26. **Three equip modes** — `Individual` (parts equipped one-by-one), `Separable` (linked suit, disassemblable), `Inseparable` (single piece, parts for damage tracking only, wearable with gaps). (Q43, R16)
27. **Multi-compartment containers from parts** — each container-capable `ItemPartComponent` owns a `Compartment` with independent volume, weight, access speed, and `IsDetachable`. Total container capacity = sum of compartments. (Q26, Q29, Q30)
28. **Material type determines wear layer consumption with fixed costs** — `MaterialCategoryGroup` (LightLayer, MediumLayer, HeavyLayer) is a property of the **material definition**, not the body part or species (Q55). Cloth consumes 1 slot. Leather consumes 2 slots. Metal consumes 3 slots. All costs are fixed integers — no "all remaining" concept (Q59). Each body part has `MaxWearSlots` defaulting to 6, **configurable per species/body part (Q63, S8/R29)**. `MaterialCategoryGroup` includes `int LayerOrder` for data-driven equip/unequip ordering (S10/R31). EquipService checks material of item being equipped to determine slot consumption. Equip-order constraint (S5): innermost-layer-first. (Q34, Q38, Q46, Q55, Q59, S5, Q63, S8, S10)
29. **AssembledItem gains IWorldPresence and flags** — `IsPlaceable`, `IsWearable` flags (not mutually exclusive). A backpack can be both. A chest is placeable only. Implements `IWorldPresence` for position/rotation/segment. (Q25, Q27, Q28, Q41)
30. **Organs are child body parts** — `BodyPartComponent.ParentBodyPartId` + `ChildOrganIds` model containment. `OrganDefinition` per species: count, vital flag, death timer, optional special ability. Extensible for custom organs. (Q36, Q45, R11)
31. **Combat uses a 9-step damage pipeline** — `DamagePipelineService` orchestrates: HitLocation -> ArmourResolution -> Wound -> TissueDepth -> WoundDepth -> OrganDamage -> InjuryEffects -> CriticalInjury -> Bleed. (G5, R18)
32. **Injury effects are data-driven** — `InjuryEffectDefinition` defines effects per organ/body-part type with species filter. Both immediate and over-time effects. Enables species-specific combat consequences (dragon fire gland, spider venom). (Q37, Q40, R12)
33. **Death is per-vital-organ with timers** — `DeathTimer` per destroyed vital organ. Brain = instant death. Heart = minutes. Multiple concurrent timers; shortest wins. **Healing deferred (Q54)** — timers run to completion for now. (G4, R13)
34. **Weapon type affects penetration depth** — piercing weapons (spear) get depth bonus, slashing weapons (sword) get penalty, blunt weapons (mace) get bone damage bonus. Data-driven per weapon type. (Q44, R14, R20)
35. **Armour degrades per-part to scrap** — each `ArmourPartCoverage` has durability. Zero durability = destroyed = scrap. Inseparable armour remains wearable with coverage gap at destroyed part. (G6, R15)
36. **Per-finger ring slots** — each finger is a `BodyPartComponent`. `BodyPartWearCapability` includes `MaxRings` per finger. Species-configurable. (Q47, R19)
37. **Deferred content for dungeon containers** — `PlacedObject.IsDeferredContent` = lazy hydration. Contents generated on first interaction, not at dungeon generation. Reduces memory footprint. (Q42, R17)
38. **Multi-part armour coverage** — a single armour piece (AssembledItem) can cover multiple body parts. Each part contributes `ArmourPartCoverage` entries. Damage degrades the specific part, not the whole suit. (Q33, Q39)
39. **Species definitions are one JSON file per species** — stored in `species/{speciesId}.json`. Contains body part configs, organ definitions, hand count, wear capabilities, initial equipment loadouts. Read-only reference data loaded by `SpeciesDefinitionService`. (Q49, S1/R22)
40. **Deferred content saves only the flag** — `IsDeferredContent = true` is persisted; contents are NOT pre-generated. Contents vary across loads, which is acceptable. Generated on first interaction via `DeferredContentGeneratorRegistry`. (Q50, S4/R25)
41. **Character initial equipment from data** — monsters get randomly generated armour sets from available materials. Players start with basic clothes defined per character in JSON files. Future: proper UI for outfit creation. (Q51)
42. **Single-compartment containers suppress the label** — UI only shows compartment labels when there are multiple compartments. Single-compartment containers display contents without a section header. (Q52)
43. **Inseparable armour with missing parts remains equippable** — an Inseparable item with destroyed parts can still be equipped normally. Missing parts create coverage gaps but do not prevent equipping. (Q53)
44. **Healing is deferred** — death timers, organ damage recovery, and wound healing are future scope. The current design supports healing hooks but no healing system is implemented yet. (Q54)
45. **DamageReport captures full pipeline results** — `DamagePipelineService` returns a `DamageReport` value object with outcomes from all 9 steps. Enables combat log, damage preview, and unit testing. (S2/R23)
46. **No species JSON schema validation** — species definition files are not schema-validated on load (Q56). Only structural coherence is checked (S6). Formal schema enforcement deferred.
47. **DeferredContentGeneratorRegistry registers at startup** — all content generators register eagerly at application startup (Q57). Fail-fast if a required generator is missing. No lazy/on-demand registration.
48. **DamageReport uses object pooling** — `DamageReport` instances are pooled and reused to reduce allocation pressure in large battles (Q58). Reset all fields on acquire from pool.
49. **Wear slot costs are fixed integers with configurable MaxWearSlots** — every material has a fixed slot cost: LightLayer=1, MediumLayer=2, HeavyLayer=3 (Q59). MaxWearSlots defaults to 6 but is **configurable per species/body part (Q63, S8/R29)**: dragon torso=9, fairy arm=3, human torso=6 (default). No "all remaining" concept. Allows flexible layering: 6 cloth, 3 cloth + 1 metal, 1 cloth + 1 leather + 1 metal, etc.
50. **Equip-order is innermost-layer-first; unequip is strict reverse** — items must be equipped from lightest to heaviest layer (S5/R26). Cloth before leather before metal. **Unequip must follow strict reverse order (Q61):** outermost (highest LayerOrder) first. No auto-cascade — player manually removes in order. Uses `MaterialCategoryGroup.LayerOrder` integer comparison (S10/R31). Severance bypasses ordering. EquipService rejects violations in both directions.
51. **Monster armour generated at dungeon creation** — each monster is assigned its own random armour during dungeon generation (Q60). Armour stored per dungeon alongside monster data. Same pattern as existing weapon generation. Not deferred content — generated and persisted with dungeon state.
52. **SpeciesDefinitionService validates coherence on load** — organ/body-part reference integrity checked when species data is loaded (S6/R27). ParentBodyPartId and ChildOrganIds must reference valid entries. Fail-fast with descriptive errors.
53. **DamageReport includes armour-break events** — explicit `ArmourBreakEntry` list captures which armour parts broke, what scrap was created, and which body parts are now exposed (S7/R28). Feeds combat log directly without UI diffing state.
54. **Damage pipeline is pure calculation** — `DamagePipelineService.ResolveDamage` returns a `DamageReport` value object with zero side effects (Q62, S9/R30). Does NOT create scrap, update equipment, modify creature state, or fire UI events. Pure function: input (target + attack) -> output (report). Testable in isolation.
55. **CombatOutcomeProcessor owns all combat side effects** — new service that consumes `DamageReport` and performs: durability updates, scrap creation from armour breaks, worn item removal, wound/injury application, death timer starts, UI event firing (Q62, S9/R30). Separation of concerns: calculation vs mutation.
56. **MaxWearSlots is configurable per species/body part** — `BodyPartWearCapability.MaxWearSlots` defaults to 6 but can be overridden in species JSON (Q63, S8/R29). Dragon torso=9, fairy arm=3, human torso=6. Enables meaningful species differentiation in equipment capacity.
57. **LayerOrder on MaterialCategoryGroup enables data-driven ordering** — `int LayerOrder` field (LightLayer=1, MediumLayer=2, HeavyLayer=3) replaces hard-coded group name comparisons in EquipService (S10/R31). Scales with new groups (future UltraHeavyLayer=4). Both equip and unequip use integer comparison.
58. **DamageReport pool is single-threaded** — simple `Stack<DamageReport>` pool (Q64). No `ConcurrentBag` or thread-safe pool needed. Gameplay logic is single-threaded. Can upgrade to concurrent pool if multi-threading is added later.
59. **Unequip-order has a severance exception** — body part severance bypasses the strict reverse unequip order (Q61). Physical destruction overrides layer ordering constraints. All worn items on severed parts detach regardless of layer position.
60. **SeveranceService isolates severance cascade logic** — body part severance has complex cascading effects (worn item detachment, organ destruction, bleed spike, limb becomes PlacedObject) that warrant a dedicated service (Q65, S11/R32). CombatOutcomeProcessor delegates to SeveranceService when WoundSeverity = Severed. Prevents god-class bloat.
61. **Multi-hit attacks use batch processing** — AoE or multi-hit attacks produce multiple DamageReports that are processed as a batch by CombatOutcomeProcessor (Q66). Mutation steps run per-report, but UI events are consolidated into a single batch — summary combat log entries and a single status update at the end.
62. **Pipeline reads live state directly** — DamagePipelineService and ArmourResolutionService read current durability, wound state, and worn items from live objects (Q67). Read-only access, no pre-snapshot needed. Single-threaded gameplay (Q64) prevents mid-pipeline state changes. If multi-threading is added, snapshot approach would be needed.
63. **CombatService is the single entry point for combat damage resolution** — thin orchestrator that owns the flow: pipeline -> processor -> pool return (Q68, S12/R33). AI, player actions, and traps call CombatService. **Combat damage only (Q70)** — non-combat damage (fall, poison, lava) is future scope with separate handling. Callers do not need to know about pipeline/processor/pool internals.
64. **4-service combat architecture** — combat resolution uses four services with clear separation: CombatService (orchestrator) -> DamagePipelineService (pure calculation) -> CombatOutcomeProcessor (mutation and side effects) -> SeveranceService (severance cascades). Each service has a single responsibility and is independently testable.
65. **Severed limb and worn items stay together as one PlacedObject** — when a body part is severed, it becomes a single PlacedObject (Category: BodyPart) with attached worn items still on it (Q69). Worn armour on the severed limb is effectively scrap — damaged beyond use. Player picks up the limb as one object.
66. **Severance bleed rates are data-driven per species and body part** — `SeveranceBleedRate` defined in species definition per body part type (Q72). Larger limbs (leg) bleed more than smaller ones (finger). Species-specific: troll regeneration could reduce severance bleed. No fixed multiplier.
67. **CombatSource identifies the attacker for attribution** — `CombatSource` parameter on CombatService and CombatOutcomeProcessor (S13/R34). Enables combat log attribution, AI retaliation targeting, experience/kill tracking, and UI presentation per source type. Prevents fragmented attribution events.
68. **SeveranceReport follows the DamageReport pattern** — SeveranceService returns a `SeveranceReport` value object capturing all cascade outcomes (S14/R35). CombatOutcomeProcessor consumes it for UI event consolidation. Keeps "mutation returns data, caller fires events" pattern consistent across the combat system.
69. **Multi-target batching for AoE attacks** — CombatService supports `ResolveCombatBatch(List<CombatTarget>, CombatSource)` for AoE hitting multiple creatures (Q71). Cross-target UI consolidation: "The fireball hits 3 enemies..." as a single summary log entry. Each target processed independently with its own DamageReport(s).
70. **Damage pipeline supports configurable step skipping** — `PipelineStepConfig` controls which of the 9 steps execute (Q73). Default runs all steps for combat damage. Non-combat damage (fall, poison, lava) reuses the same pipeline with HitLocation and ArmourResolution skipped. Avoids duplicating pipeline logic for different damage types.
71. **CombatTarget is one attack instance** — `CombatTarget` value object: `{ CreatureEntity Target, AttackDefinition Attack, BodyPartComponent? ForcedHitLocation }` (S15/R36). Multiple CombatTarget entries for the same creature represent multiple attacks (Q74, e.g. dual-wielding). Optional `ForcedHitLocation` enables aimed strikes.
72. **Severance converts armour to scrap using the established pattern** — worn armour on a severed limb is converted to scrap objects using the same pattern as ContainerDestructionService: same primary material, `IsScrap` flag, weight halved (Q75). Non-armour items (rings, amulets) survive severance intact.
73. **Zero severance bleed rate means no bleed** — if `SeveranceBleedRate` is 0 for a species/body part (e.g. golem's stone arm), SeveranceService skips the bleed spike entirely (Q76). `SeveranceReport.BleedRateApplied` = 0. Enables non-biological creatures.
74. **CombatSource supports self-inflicted damage** — reflected spells or self-damage use CombatSource where attacker = target (Q77). AI retaliation logic checks for self-target and skips retaliation. XP attribution skipped for self-damage. Combat log renders appropriately.
75. **SeveranceReport separates scrap from surviving items** — `WornItemsAsScrap` (armour converted to scrap) and `SurvivingItems` (rings, amulets intact) are separate lists on SeveranceReport (S16/R37). CombatOutcomeProcessor routes scrap to ScrapCleanupService and leaves surviving items on the PlacedObject.
76. **EnvironmentalDamageService is reserved for non-combat damage** — placeholder service name prevents CombatService scope creep (S17/R38, Q70). Will call DamagePipelineService with reduced PipelineStepConfig (Q73). Not implemented until non-combat damage types are in scope.
77. **Non-combat damage uses EnvironmentalSource, not CombatSource** — `EnvironmentalSource` value object carries `DamageTypeName` (e.g. "Lava", "Fall") and optional `SourceDescription` for death log and UI attribution (Q78). CombatSource remains combat-only. No attacker entity for environmental damage. No XP awarded for environmental deaths.
78. **Aimed strikes carry a configurable accuracy penalty per body part** — `ForcedHitLocation` on `CombatTarget` triggers a per-body-part accuracy penalty (Q79). Smaller/harder-to-reach parts (Head) have higher penalty than larger targets (Torso). Penalty is data-driven, applied as a modifier in hit-chance calculation.
79. **Spell attacks use the same CombatTarget pipeline as physical attacks** — spells create a `CombatTarget` with the spell's `AttackDefinition` (Q80). Spells have a chance to miss and flow through the same hit-chance, armour resolution, and wound pipeline. No separate spell damage bypass. AoE spells use `ResolveCombatBatch`.
80. **Severance scrap is reprocessable in the processing scene** — scrap from severed limb armour follows the same reprocessing path as container destruction scrap (Q81, R7). Different materials may require different processing methods. Recovery chain: armour -> scrap (50% weight) -> material (90% of scrap) = 45% total recovery.
81. **AI has no special behaviour on self-inflicted damage** — beyond skipping retaliation (Q77), damage is processed normally through the pipeline (Q82). No confused/dazed status from self-damage. Keeps AI behaviour simple.
82. **EnvironmentalDamageService distinguishes instant from over-time damage** — two separate methods: `ApplyInstantDamage` for one-shot damage (fall, spike trap) and `ApplyOverTimeDamage` with tick rate for sustained damage (poison, lava, drowning) (Q83). Each tick calls DamagePipelineService with reduced PipelineStepConfig.
83. **Aimed strike penalty data lives on the BodyPartComponent definition** — each body part type declares its `AimedStrikePenalty` field in the species definition (Q84). Smaller/harder-to-reach parts (Head, Finger) have higher penalty than larger targets (Torso, Leg). Data-driven, not hard-coded. Used by hit-chance calculation when `CombatTarget.ForcedHitLocation` is set.
84. **Cause-of-death is persisted** — on creature death, the killing `CombatSource` or `EnvironmentalSource` is stored as the cause of death (Q85). Enables death screen ("Killed by Orc Warrior — sword to the head"), obituary, and post-mortem review. Persisted with the creature's death state data alongside decay/timer information.
85. **Spell AttackDefinition shape is deferred** — the specific structure of spell AttackDefinitions is future scope (Q86). The pipeline already supports spells via `CombatTarget` with spell's `AttackDefinition` (Q80). Shape design deferred to when the spell system is designed.
86. **Environmental over-time tick lifecycle is deferred** — tick start/stop/pause management is an implementation detail of `ApplyOverTimeDamage` (Q87). Deferred until EnvironmentalDamageService moves from placeholder to implementation. No design decisions needed now.
