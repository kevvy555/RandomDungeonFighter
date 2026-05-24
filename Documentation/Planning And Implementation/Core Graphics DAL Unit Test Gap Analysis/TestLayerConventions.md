# Test layer conventions

Date: 2026-05-22

## Projects

| Project | Role |
| --- | --- |
| `RandomDungeonFighter.CoreGameEngine.Tests` | Fast unit tests for pure Core logic. Avoid large temp definition trees unless unavoidable. Target sub-second runs. |
| `RandomDungeonFighter.CoreGameEngine.IntegrationTests` | Multi-type workflows, dungeon generation presets, save/load with temp dirs (`Path.Combine(Path.GetTempPath(), "rdf-*-" + Guid)`). |
| `RandomDungeonFighter.DAL.Tests` | Direct behavioral tests of DAL production types (storage, repositories). |
| `RandomDungeonFighter.GraphicsEngine.Tests` | Rendering math, presentation policies, and Graphics services. Full MonoGame boot is not required for most tests. |

## File layout

Mirror the source tree: `{SourceFolder}/{TypeName}Test.cs`.

## Gate

After each phase, run `dotnet test` on the solution test projects before merge.

CI: `.github/workflows/dotnet-tests.yml` runs Core unit, Core integration, DAL, and Graphics test projects on Windows.

Coverage baselines: [CoverageBaselines.md](CoverageBaselines.md).
