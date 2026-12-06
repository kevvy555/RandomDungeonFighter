# RandomDungeonFighter AI development contract

## Before writing code
Read this file in full. Read relevant implementation, specifications and tests before changing code. Identify the canonical owner, dependencies and impacted callers. For substantial design changes explain the intended design before implementation unless already approved. Do not start unapproved work. Read applicable scoped instructions where present; this file takes precedence over conflicting legacy instructions.

## Ownership and architecture
- CoreGameEngine owns gameplay, domain state, rules, simulation, engine-independent orchestration, commands and UI flow. No Godot, Stride, MonoGame or Nez dependencies or engine-specific types in Core.
- DAL owns persistence, repositories, definitions and storage adapters, not gameplay or rendering. ServiceLayer and Common retain their existing responsibilities. Compose concrete dependencies at the application boundary; Core does not depend on concrete DAL implementations.
- Godot Game owns startup, composition, scene lifecycle and input routing. Godot GraphicsEngine owns rendering, camera, meshes and visual animation. Godot UI owns native screens, presentation and transient view state. Presentation reads authoritative state and dispatches intent, never duplicates rules.
- Legacy GraphicsEngine uses Nez conventions when maintenance is necessary. Legacy Stride and Nez remain behavioural references until accepted cutover. Do not expand them or introduce new dependencies on them.
- Existing production gameplay retains the sparse universal 3D grid and SpatialCoordinate until accepted cutover. Feature #269 WorldEngine lab uses approved hierarchical reference frames and canonical 1024 m signed-long segments/double offsets (D17-D25), cube-sphere surface addressing, SI units and derived render-local coordinates. Lab and production are isolated sessions; never create two authorities for a single session. WorldEngine domain and imported generation/substance libraries remain engine-independent. Feature #269 Cut 1 originally authored implementation and tests without compilation or execution; after the user's initial local trial on 2026-12-05, automated regression execution is explicitly approved for stabilisation. Cut 2 (D41-D52, approved 2026-12-06): author all stories and code/tests without compilation or execution; user validates locally. Cut 3 approved 2026-12-06: continuous sparse terrain, streaming and seamless travel laboratory; author stories and code/tests only, local user validation. Dedicated lab workflow remains dispatch-only during these phases. Preserve all acceptance gates. Legacy Feature #1 toolchain notes are historical; #269 targets .NET 10 and Godot 4.7.2 pending validation.

## Development principles
SOLID, DRY, KISS and YAGNI are mandatory, applied pragmatically.
- Single responsibility: cohesive classes and methods; coordinators delegate rather than accumulating unrelated tasks.
- Open/closed: use existing extension points for real variation; avoid speculative frameworks.
- Liskov substitution: implementations respect documented invariants, errors and behavioural guarantees; author contract tests where needed.
- Interface segregation: focused contracts, not oversized interfaces or generic context bags.
- Dependency inversion: domain depends on abstractions where real boundaries require them, not concrete presentation or persistence.
- DRY: search existing code/tests and reuse canonical rules, models and algorithms; extract shared behaviour rather than duplicate; remove superseded implementations after accepted cutover.
- KISS: favour straightforward composition, explicit names and state transitions, guard clauses, injected dependencies and cohesive methods over needless wrappers.
- YAGNI: implement approved requirements only; record unrelated debt and speculative features separately.
- Production code must be complete, including registration, validation, mapping and error handling. No TODO-only flows, hidden mutable globals, silent exception swallowing or fake gameplay. Handle nulls, invalid ranges, missing data/resources and lifecycle failures explicitly. Approved functional primitive graphics are not incomplete gameplay.
- Follow established conventions and use ASCII-only text in user-facing UI.

## Architecture review
At each story boundary review the actual diff: canonical owner, reuse, dependency direction, cohesive responsibilities, contracts, error paths, test coverage, duplicate code and scope. Record concrete evidence, exceptions and unresolved risks on the story. Do not claim tests passed without execution.
- Source file >1,000 physical lines: review ownership and record extraction plan.
- Method >150 lines: review responsibility and extract cohesive units where warranted.
- New/enlarged method >300 lines or >15 parameters: mandatory architectural review and explicit user approval for new/enlarged oversized methods; justify parameter groups. Existing oversized methods are debt, not precedent. Do not split arbitrarily or hide complexity.
- No Android/JVM/APK-specific rules or hard MineIT ticket size caps apply. Split stories if scope is incoherent or review cannot be effective.

## Planning and GitHub tracking
Each approved feature has one parent issue, ordered child issues and a single feature branch from current Development. Record actual GitHub references and branch in a workstream manifest. Keep a draft PR until validation is complete; do not merge unvalidated work. Use Feature: #N and Ticket: #N commit trailers for implementation checkpoints. Planning commits spanning multiple documentation stories may list their IDs explicitly. Link child issues using the parent checklist when native sub-issue API is unavailable. Do not misrepresent links as native relationships.
Create repository-relative feature planning folders under RandomDungeonFighter.Specification/Planning And Implmentation/. Maintain decisions, parity, implementation evidence and deliberate divergences. Preserve saves by default; incompatible changes require explicit approval and safe handling.

## Testing
Write new tests for added logic and update tests for changed logic. Mirror source folder structure and name test files {SourceFileName}Test.cs. Preserve regression coverage; never weaken tests to obtain a pass. For pure visual layout, document why isolated unit tests are not meaningful and include manual/appropriate UI validation. Ordinarily validate coherent work and run full regression before merge. Record exact SHA, commands, results/counts, and remaining risks.

## Approved Godot rapid migration exception (Feature #1)
D01-D16 approved 2026-11-29. See migration specification. Implement all declared migration stories on feature/godot-3d-migration before executing any automated unit, integration or UI tests, local or CI. Avoid routine compile/run cycles; essential compilation-only diagnostics are allowed with documented reason and no test execution. Do not trigger test workflows during implementation. If an automatic workflow conflicts, resolve narrowly before implementation and record it; do not weaken final gates. Mark story checkpoints implementation complete, pending validation. No gameplay implementation during planning preparation.
Use Godot 4.5.1 .NET / C# / .NET 8; new host, graphics and UI projects with one resource root. Preserve engine-independent logic and canonical sparse world; physical space, surface, underground and crafting previews become 3D. Functional primitives/colours permitted; no new GLBs. Native UI follows approved body damage POC. Legacy remains reference. Preserve saves where practical; explicitly approve breaks.
After every implementation story is complete, run compilation, unit/integration tests, Godot runtime validation, end-to-end/manual regression and Windows export. Fix failures on the same branch, record stabilisation issues and repeat affected validation on changed SHA. No cutover until complete parity, no critical defects, final regression green and user acceptance. Retire legacy production dependencies only at approved cutover.
