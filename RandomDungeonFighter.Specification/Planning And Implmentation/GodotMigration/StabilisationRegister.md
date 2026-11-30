# Stabilisation register

Not started; implementation gate S60 not reached. No tests run. When gate opens, create linked defects for compiler, startup, data, integration, world, movement, animation, combat, UI, crafting, save/network and performance failures. Track issue ID, severity, reproduction, expected/actual, owner, fix SHA, tests and runtime evidence, state. Prioritise build -> Core unit -> integration -> startup -> gameplay flows -> final regression/export. Do not count a deferred or unexecuted test as passing.


## Implementation hand-off (2026-11-30)
All implementation checkpoints prepared for sign-off; see FinalParityMatrix and ValidationPlan. No compiler/test/runtime results yet. First actual build/restore and regression runs will establish defects; no presumed green status. Candidate SHA must be recorded from clean checkout/CI. Do not merge or close parent feature until final regression, manual/native scenarios, export and user acceptance.
