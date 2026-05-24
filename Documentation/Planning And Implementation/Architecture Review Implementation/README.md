# Architecture Review — Implementation Documents

Date: 2026-05-22

Parent review: [Core Graphics Architecture Review plan](.cursor/plans/core_graphics_architecture_review_0d94bb7d.plan.md) (Cursor plan) and staged refactor sections therein.

This folder contains **one implementation document per architectural issue**, grouped by **issue type** (review domain). Each document is intended for an implementer: deep dive on current behavior, target design, step-by-step plan, tests, risks, and links to related specs.

## Folder map (by issue type)

| Folder | Issues | Theme |
|--------|--------|--------|
| [CoreGameplaySimulation](./CoreGameplaySimulation/) | 1–4 | Session controller, pose/collision contracts, RNG, multiplayer placement |
| [RenderingGraphics](./RenderingGraphics/) | 5–8 | Mining/melee presentation split, drops, renderer guardrails |
| [InputHandling](./InputHandling/) | 9–10 | Pointer input abstraction, gameplay input mask |
| [UI](./UI/) | 11–12, Host | Inventory UI, mega-scenes, `Game1` composition root |
| [CombatInteraction](./CombatInteraction/) | 13–14 | Combat pipeline policy, monster tick ownership |
| [WorldDungeon](./WorldDungeon/) | 15–16 | Generation settings vs algorithms, world seed determinism |
| [DataPersistence](./DataPersistence/) | 17–18 | Save serializer split, DAL-backed definitions |
| [TestingDebugging](./TestingDebugging/) | 19–21 | Unit vs integration split, arch boundary tests, rename cleanup |

## Issue index

| ID | Title | Severity | Stage | Document |
|----|-------|----------|-------|----------|
| 1 | GameSessionController decomposition | High | 3 | [Issue01](./CoreGameplaySimulation/Issue01-GameSessionController-Decomposition.md) |
| 2 | Player weapon pose provider | Medium | 2 | [Issue02](./CoreGameplaySimulation/Issue02-PlayerWeaponPoseProvider.md) |
| 3 | Combat RNG determinism | Medium | 1 | [Issue03](./CoreGameplaySimulation/Issue03-Combat-RNG-Determinism.md) |
| 4 | Multiplayer extract from Core | Medium | 3 | [Issue04](./CoreGameplaySimulation/Issue04-Multiplayer-Extract-From-Core.md) |
| 5 | MiningSwingHandler presenter split | High | 2–3 | [Issue05](./RenderingGraphics/Issue05-MiningSwingHandler-Presenter-Split.md) |
| 6 | Melee orchestration to Core | High | 3 | [Issue06](./RenderingGraphics/Issue06-MeleeCombat-Orchestration-To-Core.md) |
| 7 | Unify drop landing models | Medium | 2 | [Issue07](./RenderingGraphics/Issue07-Unify-Drop-Landing-Models.md) |
| 8 | Renderer read-only guardrails | Low | 1 | [Issue08](./RenderingGraphics/Issue08-Renderer-ReadOnly-Guardrails.md) |
| 9 | Unified pointer input | Low–Medium | 2 | [Issue09](./InputHandling/Issue09-Unified-Pointer-Input.md) |
| 10 | Gameplay input mask policy | Medium | 1 | [Issue10](./InputHandling/Issue10-GameplayInputMask-Policy.md) |
| 11 | Inventory command adapters | Medium | 2 | [Issue11](./UI/Issue11-Inventory-Command-Adapters.md) |
| 12 | Mega-scene extraction | Medium | 3 | [Issue12](./UI/Issue12-Mega-Scene-Extraction.md) |
| Host | Game1 composition root (major finding #10) | Medium | 3 | [Host-Game1](./UI/Issue-Host-Game1-Composition-Root.md) |
| 13 | Protect combat pipeline (strength) | Policy | 1 | [Issue13](./CombatInteraction/Issue13-Protect-Combat-Pipeline.md) |
| 14 | Monster tick in session | Medium | 2 | [Issue14](./CombatInteraction/Issue14-Monster-Tick-In-Session.md) |
| 15 | GenerationController split | Medium | 2 | [Issue15](./WorldDungeon/Issue15-GenerationController-Split.md) |
| 16 | World/run seed threading | Low | 1–2 | [Issue16](./WorldDungeon/Issue16-World-Run-Seed-Threading.md) |
| 17 | SaveGameSerializer decomposition | High | 2–3 | [Issue17](./DataPersistence/Issue17-SaveGameSerializer-Decomposition.md) |
| 18 | DAL-backed definitions | Medium | 3 | [Issue18](./DataPersistence/Issue18-DAL-Backed-Definitions.md) |
| 19 | Core unit test split | Medium | 1–2 | [Issue19](./TestingDebugging/Issue19-Core-Unit-Test-Split.md) |
| 20 | Graphics boundary arch tests | Medium | 1 | [Issue20](./TestingDebugging/Issue20-Graphics-Boundary-Arch-Tests.md) |
| 21 | Contollers folder rename | Low | 1 | [Issue21](./TestingDebugging/Issue21-Controllers-Folder-Rename.md) |

## Cross-cutting specs (read before implementing)

- [Persistence Save Continue Consistency Audit](../Persistence%20Save%20Continue%20Consistency%20Audit/PersistenceConsistencyAudit.md) and [PersistanceFixes](../Persistence%20Save%20Continue%20Consistency%20Audit/PersistanceFixes/) — **Issue 17** must align with G1–G8.
- [World Drop System Unification](../World%20Drop%20System%20Unification/Implementation%20Plan.md) — **Issue 7**.
- [MiningSwingObbTrigger](../MiningSwingObbTrigger/MiningSwingObbTrigger.md), [MeleeCombatPipelineTrace](../MeleeCombatPipelineTrace/MeleeCombatPipelineTrace.md) — **Issues 5–6**.
- [Unit Test Gap Analysis](../Core%20Graphics%20DAL%20Unit%20Test%20Gap%20Analysis/Unit%20Test%20Gap%20Analysis.md) — **Issues 19–20**.

## Suggested execution order (dependencies)

```mermaid
flowchart TD
  I3[Issue03 RNG]
  I10[Issue10 InputMask]
  I13[Issue13 Combat policy]
  I19[Issue19 Unit tests]
  I20[Issue20 Arch tests]
  I21[Issue21 Rename]
  I8[Issue08 Renderer guard]
  I2[Issue02 Pose provider]
  I14[Issue14 Monster tick]
  I7[Issue07 Drops]
  I5[Issue05 Mining presenter]
  I17[Issue17 Serializer + G1]
  I1[Issue01 GSC split]
  I6[Issue06 Melee to Core]
  I4[Issue04 Multiplayer]
  I18[Issue18 Definitions]
  I3 --> I16
  I19 --> I1
  I20 --> I5
  I17 --> I1
  I2 --> I5
  I2 --> I8
  I14 --> I6
  I7 --> I5
  I5 --> I6
  I1 --> I4
```

**Stage 1 (safe):** 3, 8, 10, 13, 19 (bootstrap), 20, 21, 16 (partial), 17-G1 only via [G1 doc](../Persistence%20Save%20Continue%20Consistency%20Audit/PersistanceFixes/G1-TraversalModeAndControllerSnapshot.md).

**Stage 2:** 2, 7, 9, 11, 14, 15, 17 (serializer split start), 5 (phase 1).

**Stage 3:** 1, 4, 5 (phase 2), 6, 12, 18, Host Game1.

## Document template (each issue file)

Every issue file follows the same sections:

1. Metadata (severity, stage, depends on, related issues)
2. Deep dive — current architecture and code paths
3. Problem analysis — why it matters, future failure modes
4. Target design — contracts, types, ownership
5. Implementation plan — ordered steps with file touch list
6. Testing strategy — unit, integration, manual
7. Acceptance criteria
8. Risks, rollback, and migration notes

## Global acceptance criteria (from review)

See parent plan section 9. Individual issue docs add measurable checks.
