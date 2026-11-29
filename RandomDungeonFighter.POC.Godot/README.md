# Godot body damage UI — visual POC

Standalone, Windows-targeted visual discovery using Godot 4.5.1 .NET and the .NET 8 SDK. No changes to the existing game, no integration and no automated tests. The renderer is GL Compatibility because this is a 2D UI layout evaluation, not a 3D benchmark.

## Run on Windows

1. Install the **.NET** edition of Godot 4.5.1 and .NET 8 SDK.
2. From this folder, run `dotnet build` to compile.
3. Import `project.godot` in Godot Project Manager, then press F6 for the BodyDamage scene or F5 for the main scene. Alternatively launch the Godot .NET executable with `--path .`.
4. Try the External/Organs tabs, scroll the body-part list and resize the window.

The entire screen is built with native Godot Control nodes and containers in C#. SVGs are only diagram artwork, not screenshots of UI. The body-part list and selected detail are intentionally static. Gold outlines denote the selected left forearm. The front view follows anatomical left/right. The sample uses wound categories and organ health inspired by the existing CoreGameEngine; values and tissue indicators are illustrative, not calculations or new simulation rules.

A dedicated player-facing damage screen was not located during source inspection; this is a new layout based on the existing body-part model rather than a pixel-perfect port. No existing assets are required. The root solution is intentionally unchanged.

## Evaluate

- Native container layout, spacing, typography and theme overrides.
- Scrollable list, tabs, status bars, SVG clarity and responsive scaling.
- How easily the design can be modified in C#.

The prototype uses a 1440x900 reference canvas with aspect-preserving stretch; it is not a final responsive layout. Build and visual verification must be performed using the Godot .NET editor/runtime.
