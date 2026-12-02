# S01 / #81 implementation evidence

Base planning commit cf50e31f5990b195eb9e0fa0cd54a65aa93af75f. The open-shaft gravity exemption in PhysicalPlayerMotion.ApplyGroundGravity is narrowed to stair-specific annotations only. Shaft and JunctionEntrance cells now use existing collision-swept GroundGravity. No tuning, geometry, saves, movement input or renderer changes. Existing T/F explicit connector movement is preserved; S02 addresses suppression by invalid/blocked input.

Deliberate staged limitation: stairs still retain their legacy annotation support because PhysicalStairMotion climbs face-connected empty tread cells incrementally; blanket removal can reverse each ascent increment. S03 must replace that behaviour with actual traversable support, not close the feature with it. Bent shaft routes are not automatically traversed by gravity.

Tests: replaced the obsolete idle-holds-connector assertion with released-input fall and stable landing; added positive/negative segment boundary shaft descent with per-step bounded displacement and horizontal shaft settling; surface mouth now asserts actual support. Generated entrance route fixture only skips gravity for deliberate vertical steps, matching current UpdatePhysical; horizontal traversal still invokes gravity and may expose new defects for S03. Existing stair and ordinary room tests retained. No test execution available locally (dotnet/Godot absent); CI workflow scoped to stacked feature follows.

Architecture review: Core owns all position and support; reuses GroundGravity/TerrainMotionSolver; no duplicate state, no Godot coupling. Existing method remains cohesive. No new persisted fields. Pending runtime and managed tests; do not close validation gate.
