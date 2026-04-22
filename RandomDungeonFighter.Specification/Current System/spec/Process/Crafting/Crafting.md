# Crafting

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview

Crafting consists of two phases: **Part Fabrication** (creating individual `PartInstance` from a
`PartDef` + material, producing a part with MQ, AQ, and initial instability) and **Item Assembly**
(connecting parts into a validated `ItemInstance` graph, then finalizing). `SnapBuilderFacade`
provides a UI-assist layer for proximity-based snap attachment. All operations are deterministic
and mutation-based — no hidden state.

## Core Concepts

| Term | Definition |
|------|------------|
| **PartFabricationService** | Creates a `PartInstance` from a `CraftPartRequest`; validates, resolves def, checks material category |
| **ItemAssemblyService** | Mutates `ItemInstance`: CreateEmptyItem, Attach, Detach, Finalize |
| **SnapBuilderFacade** | UI helper: GetSnapPreview (best candidate) + TryAttachAtBestSnap (apply + validate) |
| **CraftPartRequest** | PartDefId + PrimaryMaterialId + MaterialMQ + BuildParameters |
| **MQ** | Material quality: 0–100, taken directly from `CraftPartRequest.MaterialMQ` |
| **AQ** | Assembly quality: `clamp(MaterialMQ, 0, 100)` — proxy until skill system exists |
| **InitialInstability** | `(1 - AQ/100) × 15` — lower crafting quality → higher starting instability |
| **AnchorKind** | Major (structural load-bearing) or Augment (supplementary, non-structural) |
| **ValidationContext** | Scope (Crafting/Assembly/Runtime), GameMode, DefinitionVersion, HardLimits |

## Part Fabrication (PartFabricationService)

`Craft(CraftPartRequest, defs)` flow:

1. Validate request via `IValidationService.ValidateCraftRequest` — throws on invalid.
2. Resolve `PartDef` from defs — throws if not found.
3. Check material category against `PartDef.AllowedMaterialCategories` (if specified) — throws if mismatch.
4. Compute `AQ = clamp(MaterialMQ, 0, 100)`, `MQ = MaterialMQ`.
5. Compute `initialInstability = (int)((1 - AQ/100) × 15)`.
6. Create `PartInstance(EntityId.New(), partDefId, materialId, mq, aq, defaultTransform, Durability=1.0, InstabilityState(initialInstability))`.
7. Emit `PartCrafted` event (PartId, PartDef, MQ, AQ, Instability).
8. Return `CraftPartResult(part, events)`.

## Item Assembly (ItemAssemblyService)

| Operation | Behaviour |
|-----------|-----------|
| `CreateEmptyItem(rootPart, schema, defsVersion)` | Creates `ItemInstance` with a single root part; emits `ITEM_CREATED` |
| `Attach(item, AttachPartRequest, defs, validation, ctx)` | Adds connection tentatively → validates graph → reverts if invalid; emits `PART_ATTACHED` |
| `Detach(item, partId, defs, validation, ctx)` | Removes all incoming edges to partId → BFS-finds detached roots → removes them; validates remaining graph |
| `Finalize(item, defs, validation, ctx)` | Validates graph; sets `LifecycleState = Finalized` or `Invalid`; emits `ITEM_FINALIZED` |

`Detach` uses `AssemblyGraphUtils.GetDetachedRootsAfterConnectionRemoval` and `RemoveDetachedParts` to clean up orphaned subtrees. If the resulting graph is invalid, `LifecycleState = Invalid`.

## Snap Builder Facade (SnapBuilderFacade)

Optional UI assistance layer:

| Operation | Behaviour |
|-----------|-----------|
| `GetSnapPreview(item, SnapQuery, ctx, defs)` | Returns best snap candidate + optional derived stats preview |
| `TryAttachAtBestSnap(item, SnapQuery, ctx, defs)` | Finds best snap → applies suggested transform to dragged part → calls `ItemAssemblyService.Attach` |

- Returns `SNAP_NONE` validation failure if no candidate found.
- `IDerivedStatsService` is optional — preview stats omitted if not provided.

## Data Model

### CraftPartRequest

| Field | Purpose |
|-------|---------|
| PartDefId | Which part definition to fabricate |
| PrimaryMaterialId | Material to use |
| MaterialMQ | Quality value (0–100); drives both MQ and AQ |
| BuildParameters.DefaultTransform | Initial Transform2D for the part |

### PartInstance (at creation)

| Field | Value |
|-------|-------|
| PartId | EntityId.New() |
| DefinitionId | from request |
| MaterialId | from request |
| MQ | MaterialMQ |
| AQ | clamp(MaterialMQ, 0, 100) |
| Durability | 1.0 (full) |
| InstabilityState | (1 - AQ/100) × 15 |

## Rules & Constraints

| # | Rule |
|---|------|
| 1 | Part fabrication validates request before creating anything — throws InvalidOperationException on failure |
| 2 | Material category must match PartDef.AllowedMaterialCategories if specified |
| 3 | Attach applies tentatively and reverts on validation failure — no partial mutations |
| 4 | Detach removes the detached root AND all its downstream children (BFS) |
| 5 | Finalize validates the full graph — sets Broken if root durability depleted, Invalid if graph invalid |
| 6 | AQ = MaterialMQ until a skill system is implemented (placeholder) |
| 7 | Initial instability increases as crafting quality decreases: max 15 at AQ=0, 0 at AQ=100 |

## Open Questions

| # | Question |
|---|----------|
| 1 | AQ is a proxy for crafting skill — when will the skill system replace `clamp(MaterialMQ, 0, 100)`? |
| 2 | `DefaultHardLimits.Create()` used in PartFabricationService — are these overridable per game mode? |
| 3 | No template/blueprint save-and-load observed in these files — is that in a separate service? |
| 4 | SnapBuilderFacade uses `BuilderContext.RequiredDefinitionVersion` — how is this set from the UI? |

## Cross-References

- `PartFabricationService.cs` — part creation
- `ItemAssemblyService.cs` — item graph mutation
- `SnapBuilderFacade.cs` — UI snap assistance
- `AssemblyGraphUtils.cs` — detached root detection and removal
- docs/spec/Actor/Agent/AgentTypes/AgentTypes.md — MonsterWeaponGenerator uses assembly service at spawn
- docs/spec/Actor/Combat/WeaponMechanics/WeaponMechanics.md — assembled items degrade in combat
- docs/spec/Actor/Combat/Magic/CombatMagic.md — initial instability affects magic behaviour
