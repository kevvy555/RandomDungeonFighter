# FastNoiseLite third-party source

Upstream: https://github.com/Auburn/FastNoiseLite/tree/v1.1.1/CSharp
Version: v1.1.1 (release commit 7ccfbc1)
Original CSharp/FastNoiseLite.cs blob: 9b52a2e1633678b031587ffe1474a093f2c6aff1

The original MIT notice is preserved in the source file. Only the namespace and
internal class visibility are changed to isolate the vendor implementation from
Godot's class of the same name. No noise algorithms are modified.

Architecture review: this upstream file exceeds 1,000 lines (2,506 upstream
physical lines). It is a cohesive pinned third-party implementation, not an
application coordinator. Do not split or refactor upstream internals: doing so
would make version and determinism verification harder. Application code must
use the small SurfaceNoiseSampler adapter rather than depend on this class.
If a trusted versioned package or separately maintained dependency becomes
appropriate, replace the vendor copy through the same adapter, preserve the
MIT notice, and run reference sample/determinism regressions before changing
the generation version. No Godot or other engine references in this module.
