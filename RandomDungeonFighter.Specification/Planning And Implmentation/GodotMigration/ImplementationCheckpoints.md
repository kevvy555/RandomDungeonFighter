# Implementation checkpoints

- S03 / #4: production host, project.godot, separate world/UI roots, Godot SDK 4.5.1/net8.0. GL Compatibility chosen provisionally; no tests relevant to static config, manual startup deferred.
- S04 / #5: separate graphics/UI libraries and NUnit project, solution references. One resource root; editor scripts live in Game and library helpers are ordinary managed classes. No gameplay logic added. Assembly load/export unverified until feature validation.

All checkpoints are implementation complete pending validation unless explicitly marked otherwise. No tests or compilation executed.
