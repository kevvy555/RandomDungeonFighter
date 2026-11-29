# Implementation checkpoints

- S03 / #4: production host, project.godot, separate world/UI roots, Godot SDK 4.5.1/net8.0. GL Compatibility chosen provisionally; no tests relevant to static config, manual startup deferred.
- S04 / #5: separate graphics/UI libraries and NUnit project, solution references. One resource root; editor scripts live in Game and library helpers are ordinary managed classes. No gameplay logic added. Assembly load/export unverified until feature validation.

All checkpoints are implementation complete pending validation unless explicitly marked otherwise. No tests or compilation executed.

- S05 / #6: GameServices composes existing local stores, item/character services, GameAppController and multiplayer; startup awaits data in order. SceneHost owns mounted world/UI nodes; GameRoot handles startup errors, main-thread task completion, settings persistence on close and lifetime cancellation. NUnit tests authored for startup order and cancellation; scene lifecycle requires Godot runtime validation. Full crafting/definition/save composition belongs to S09; flow routing belongs to S07. No new domain rules. Existing DAL may fall back on load errors; review in S09. No tests/builds executed.

- S06 / #7: project dependency review, full directory inventory and targeted source audit recorded in BackendDependencyAudit.md. Core is package/project independent; dimension-specific assumptions assigned to S11-S15, S26-S29, S56-S57. Existing monster stair exclusion is a parity constraint. No backend code changes warranted at this checkpoint; detailed caller checks remain with respective stories and S59. No tests/builds executed.

- S07 / #8: wired existing GameAppController.Flow.StateChanged to native host routing; ScreenRoutes maps Core states to screen factories without independent navigation state. SessionBinding uses canonical GameSessionStore/GenerationController/GameSessionController, preserves snapshots and detaches on leaving gameplay. No replacement gameplay/session logic. Authored route and missing-session tests. Actual screen factories, injury dependency wiring, character reload and world gameplay integration belong to S08/S09/S42-S58; S07 adapter infrastructure is present but full end-to-end route parity remains pending. Missing screens reported explicitly, not simulated. No tests/builds executed.
