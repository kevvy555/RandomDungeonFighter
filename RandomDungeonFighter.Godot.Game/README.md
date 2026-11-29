# Production Godot host

Feature #1, story S03. Open project.godot using Godot 4.5.1 **.NET** and .NET 8 SDK on Windows. The application scene has distinct world and interface roots. The existing POC and legacy projects are unchanged.

Renderer: GL Compatibility initially, matching the approved POC and adequate for primitive 3D without advanced effects. This is a provisional implementation selection; reassess against 3D requirements during final validation. No runtime or compilation verification performed during migration. Do not run tests until all implementation stories are complete. The empty world/UI roots are host infrastructure, not a playable game or fake gameplay.
