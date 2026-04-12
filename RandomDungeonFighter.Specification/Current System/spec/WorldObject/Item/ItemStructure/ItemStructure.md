# Item Structure

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview

Items are graph-structured objects built from `PartInstance` nodes connected via `ConnectionInstance`
edges. One part is designated the `RootPartId`. The item graph is validated on assembly and finalization.
Each part has a `PartDef` (data definition with anchors and effect bindings), a material, MQ, AQ,
a 2D transform, durability, and instability state. Items track stress per connection and magic state.

## Core Concepts

| Term | Definition |
|------|------------|
| **ItemInstance** | The runtime item: id, root part, parts dict, connections list, tags, lifecycle, stress, magic state |
| **PartInstance** | A single component: PartId, DefinitionId, MaterialId, MQ, AQ, Transform2D, Durability, Instability |
| **PartDef** | Data definition: category, size, anchors, effect bindings, allowed material categories |
| **ConnectionInstance** | An edge: ParentPartId, ChildPartId, AnchorKind (Major/Augment), AnchorSlotId |
| **AnchorDef** | Attachment slot on a part: AnchorSlotId, Kind, AllowsMultipleChildren, MaxChildren |
| **AnchorKind** | Major (structural load-bearing) or Augment (supplementary) |
| **ItemLifecycleState** | Draft → Finalized → Broken / Invalid |
| **ItemStressState** | ConnectionStress dict (key → accumulated stress), CurrentStress, MaxTolerance |
| **ItemMagicState** | InstabilityLevel, MagicDependentJoints, IsMagicDependent, PassiveDrainPerMinuteEstimate |
| **EffectBinding** | Links a PartDef to an EffectDef with optional duration override |

## Data Model

### ItemInstance

| Field | Type | Purpose |
|-------|------|---------|
| ItemId | EntityId | Unique identity |
| RootPartId | EntityId | Entry point for graph traversal |
| Name | string | Display name |
| Parts | Dict\<EntityId, PartInstance\> | All parts in this item |
| Connections | List\<ConnectionInstance\> | All edges (parent → child) |
| Tags | HashSet\<string\> | Arbitrary item tags (case-insensitive) |
| OwnerCharacterId | EntityId? | Who owns this item |
| LifecycleState | ItemLifecycleState | Draft / Finalized / Broken / Invalid |
| StressState | ItemStressState | Per-connection accumulated stress |
| MagicState | ItemMagicState | Instability, dependency tracking |

### PartInstance

| Field | Type | Purpose |
|-------|------|---------|
| PartId | EntityId | Unique identity |
| DefinitionId | DefinitionId | References PartDef |
| MaterialId | DefinitionId | Primary material |
| MQ | int | Material quality 0–100 |
| AQ | int | Assembly quality 0–100 |
| Transform | Transform2D | Position, rotation, scale within item |
| Durability | DurabilityState | Current01 (0–1 condition) |
| Instability | InstabilityState | Instability value |

### PartDef

| Field | Purpose |
|-------|---------|
| Id | Unique definition key |
| DisplayName | Human-readable label |
| Category | Part category (structural, finishing, etc.) |
| DefaultWidth / DefaultHeight | Default size in tiles |
| Anchors | List of AnchorDef (attachment points) |
| Effects | List of EffectBinding (what effects this part grants) |
| DefaultSprite | Optional sprite reference |
| AllowedMaterialCategories | If set, restricts which material categories can be used |

### ConnectionInstance

| Field | Purpose |
|-------|---------|
| ParentPartId | Source part of the connection |
| ChildPartId | Target part attached to the parent |
| AnchorKind | Major (structural) or Augment |
| AnchorSlotId | Which anchor slot on the parent this uses |

### ItemMagicState

| Field | Purpose |
|-------|---------|
| InstabilityLevel | 0..1 (IsCollapsed when >= 1.0) |
| MagicDependentJoints | Set of ConnectionKey strings |
| IsMagicDependent | True if any joint is magic-dependent |
| CurrentEnergy / MaxEnergy | Magic energy pool (100 max) |
| PassiveDrainPerMinuteEstimate | Computed each tick for UI |

## Rules & Constraints

| # | Rule |
|---|------|
| 1 | Items start in Draft state; must be Finalized before combat/use |
| 2 | Only the root part has no incoming Major connection |
| 3 | Connections are directed (parent → child); cycles are invalid |
| 4 | AllowedMaterialCategories on PartDef restricts material selection at fabrication |
| 5 | Broken state is set when root part Durability.Current01 = 0 |
| 6 | Invalid state is set when the graph fails validation after a detach |
| 7 | MQ and AQ are both 0–100 integers; AQ is currently a proxy for MaterialMQ |

## Open Questions

| # | Question |
|---|----------|
| 1 | `ItemMagicState.CurrentEnergy` / `MaxEnergy` — is this distinct from `CharacterInstance.LifeforceCurrent`? |
| 2 | `ItemMagicState.IsCollapsed` is `InstabilityLevel >= 1.0` — but InstabilityEngine uses `HardLimitsDef.InstabilityCollapseThreshold` — are these in sync? |
| 3 | AnchorDef.AllowsMultipleChildren and MaxChildren — how are these enforced in validation? |

## Cross-References

- `ItemInstance.cs` — item runtime state
- `PartInstance.cs` — part runtime state
- `PartDef.cs` — part data definition
- `ConnectionInstance.cs` — connection record
- docs/spec/Process/Crafting/Crafting.md — assembly operations (Attach, Detach, Finalize)
- docs/spec/Actor/Combat/WeaponMechanics/WeaponMechanics.md — stress/durability on item parts
- docs/spec/Actor/Combat/Effects/Effects.md — effects sourced from PartDef bindings
- docs/spec/Actor/Combat/Magic/CombatMagic.md — instability and magic dependency on ItemMagicState
