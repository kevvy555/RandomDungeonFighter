# S02 / #82 evidence

Previous CI run 46615812379 at 6a473b16d02cfd0ed4f5a1caa63003d67f16d627: build passed; Core 703/704, DAL 9/9, Godot 119/119. GeneratedEntranceCanBeEnteredTraversedAndExitedWithBoundedPlayerMotion(3) failed on reverse path (8,5,-4), retained for S03.

Core changes: TryAdjustVertical reports actual movement, never resets fall speed for rejected intent; UpdatePhysical suppresses gravity only on accepted movement in valid connector or surface thrust context. PhysicalGroundState reports space, falling, grounded, jumping, climbing or surface thrust; no saved key state. Jump and vertical commands cannot run concurrently; existing surface ascent and space launch kept. HUD receives explicit state without reimplementing rules. Existing stairs exemption remains until S03. Tests: real controller frames for valid/released shaft climbing vs rejected vertical command in unsupported room; no fall-speed reset from invalid movement. Existing save schema unchanged.

Architecture: Core owns state; Godot only displays. GameSessionController is pre-existing 3906-line debt; only focused edits, new state enum separated. Extract physical locomotion coordinator during S04 rather than expanding legacy planar methods. Existing GameRoot is oversized; single call-site adjustment. Validation pending on changed SHA. No local execution.
