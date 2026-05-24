# Issue 13 — Protect Combat Pipeline (Architectural Strength)

**Severity:** Policy (not a defect)  
**Refactor stage:** 1  
**Depends on:** None  
**Related:** Issue 06, Issue 20, [CombatArchitectureFindings](../../Planning%20And%20Implementation/CombatSystemDeepDive/CombatArchitectureFindings.md)

---

## 1. Deep dive — current architecture (why this is the model)

### Pipeline

`CombatService.ResolveCombat`:

1. Build `DamagePacket` from `CombatTarget`
2. `DamagePipelineService.ResolveDamage` — 9 `IPipelineStep` implementations
3. `CombatOutcomeProcessor.ProcessOutcome` — severance, injuries
4. `WeaponImpactPipeline` — durability/structure
5. Event `CombatResolved` + pooled report return

### Extension points

- `PipelineStepConfig` — skip steps, force hit location
- `ResolveCombatBatch` for multi-target

### Melee uses same core

`CreatureMeleeCombatService` selects hitboxes and contact parts, then calls `CombatService` — player and monster share resolution.

---

## 2. Problem analysis

**Threats to the pipeline**

| Bypass | Location |
|--------|----------|
| HUD debug strike | `DungeonHudController` → `ResolveCombat` |
| Direct creature mutation | Any `CreatureEntity` damage shortcut |
| Mining damage to creatures | `MiningDamageService` — must be audited for combat overlap |

**Why document as issue**

- Refactors (Issues 5–6) must not reintroduce ad hoc damage paths in Graphics.

---

## 3. Target design (policy)

### Hard rules

1. **All HP, severance, armour, organ damage** go through `CombatService` (or batch API).
2. Graphics **never** mutates `CreatureEntity` health/wounds directly.
3. Environmental/mining damage uses dedicated services that internally use pipeline or a documented `NonCombatDamageSource` adapter — not duplicate armour math.
4. New damage types add `IPipelineStep` or `CombatSource` variant — not scene code.

### Soft rules

- Debug tools call `ICombatDebugService` in Core with `[Conditional("DEBUG")]`.
- Logging via `CombatResolved` subscription.

---

## 4. Implementation plan

1. Add `Combat/ARCHITECTURE.md` in Core (or section in `.github/copilot-instructions.md`).
2. Grep audit: `ResolveCombat`, `ApplyDamage`, `RawDamage` assignments outside Combat folder.
3. Refactor HUD debug to `CombatDebugService` in Core.
4. Issue 20 analyzer: Graphics project cannot reference `CombatService` except allowlist (presentation controller read-only if needed).
5. PR checklist template item: “Damage path through CombatService?”

### No large refactor required

This issue is **governance + small HUD fix**.

---

## 5. Acceptance criteria

- [ ] Written policy in repo docs.
- [ ] Zero `ResolveCombat` calls from Graphics production code (debug uses Core service).
- [ ] Analyzer or arch test fails on new Graphics→`CombatService` references.

---

## 6. Risks

**Change size:** Small | **Risk:** None
