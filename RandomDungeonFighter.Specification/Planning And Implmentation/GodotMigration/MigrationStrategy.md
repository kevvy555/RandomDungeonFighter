# Godot 3D migration strategy

Parent [#1](https://github.com/kevvy555/RandomDungeonFighter/issues/1); branch feature/godot-3d-migration; baseline Development 50d47ee2d93feabbe8762086f14ed31adb40a0bb. Approved 2026-11-29. Planning only until implementation is authorised.

## Approved decisions
- D01: Godot 4.5.1 .NET and C#/.NET 8 matching POC
- D02: New Godot projects; do not repurpose Stride or Nez
- D03: Retain all engine-independent backend logic
- D04: One continuous 3D world for space, surface and underground
- D05: Preserve universal coordinates, deterministic generation and sparse segments
- D06: Simple primitive shapes and colours; no new GLBs
- D07: Reuse anatomical definitions and animation logic
- D08: Clean native Godot UI following approved POC
- D09: Convert physical crafting and assembly previews to 3D
- D10: Complete implementation before running tests
- D11: One parent feature and one feature branch
- D12: New AGENTS.md based on Copilot and MineIT Android principles
- D13: Preserve saves where practical; breaking changes need explicit approval (legacy-save compatibility superseded by D17).
- D14: Keep legacy graphics projects as references until accepted parity
- D15: Defer artistic improvements and advanced visual optimisation
- D16: Essential compile-only diagnostics permitted; no routine validation cycles
- D17 (user-approved 2026-11-30): No existing saves need migration. Legacy save conversion/compatibility is out of scope. All new Godot saves must round-trip canonical gameplay state; no destructive deletion is requested. Keep explicit incompatible-save refusal where present.

- D18 (2026-11-30, user instructed proceeding with final stories after the proposed replacement): use the existing connected celestial generator for both Start Game and Explore Planet. Retain both entry actions; direct start chooses a supported dungeon room on the primary body. Distinct legacy standalone AABB topology and planar provider are reference-only, not a second production generator. Legacy save conversion remains waived by D17; no data deletion or legacy source removal.

## Execution
Stage 1: implement S01-S60 on one branch, author focused tests, review source and record checkpoints. Do not execute tests. Stage 2: compile, run tests, launch Godot, stabilise failures, verify parity and Windows export; use same branch and additional linked defects. User acceptance precedes cutover. Keep normal UI text/diagrams 2D, physical world and previews 3D. No fake gameplay or scope creep.

## Definition of done
All parity entries resolved, functional universe traversal and connected dungeons, animated anatomy, combat, inventory/crafting, save/resume, supported multiplayer and every existing player-facing route; no production Stride/Nez dependency; full final regression on exact SHA and manual acceptance. No unresolved critical defects. Artistic polish excluded. See ValidationPlan.md.

## Mid-migration review checkpoint
Mid-migration clarification (user authorized 2026-11-29): the existing game's behavior is the specification; migrate mainly presentation and adapt engine-independent code only for necessary 3D compatibility or identified integration gaps. One continuous authoritative physical world; no live parallel planar world. Maintain D01-D16. Dependency-driven execution and expanded issue contracts are in MidMigrationAudit.md.
