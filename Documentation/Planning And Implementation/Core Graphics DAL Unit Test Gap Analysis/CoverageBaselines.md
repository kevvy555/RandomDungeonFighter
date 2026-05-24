# Coverage baselines

Date: 2026-05-22 (80% plan review)

## Test gate

| Project | Tests |
| --- | ---: |
| `RandomDungeonFighter.CoreGameEngine.Tests` | 798 pass, 1 skip |
| `RandomDungeonFighter.CoreGameEngine.IntegrationTests` | 470 |
| `RandomDungeonFighter.DAL.Tests` | 31 |
| `RandomDungeonFighter.GraphicsEngine.Tests` | 703 |

Phased plan to reach **80%** on Core + Graphics unit assemblies: [80-Percent-Coverage-Plan.md](../Core%20Graphics%2080%20Percent%20Coverage%20Plan/80-Percent-Coverage-Plan.md).

## Line coverage snapshot (OpenCover sequence points)

Collected with:

```powershell
dotnet test RandomDungeonFighter.CoreGameEngine.Tests --configuration Release --collect:"XPlat Code Coverage" --results-directory TestResults/coverage-core -- DataCollectionRunSettings.DataCollectors.DataCollector.Configuration.Format=opencover
dotnet test RandomDungeonFighter.GraphicsEngine.Tests --configuration Release --collect:"XPlat Code Coverage" --results-directory TestResults/coverage-gfx -- DataCollectionRunSettings.DataCollectors.DataCollector.Configuration.Format=opencover
scripts/Measure-Coverage.ps1 -CoverageXml TestResults/coverage-core/<guid>/coverage.opencover.xml -AssemblyFilter CoreGameEngine
scripts/Measure-Coverage.ps1 -CoverageXml TestResults/coverage-gfx/<guid>/coverage.opencover.xml -AssemblyFilter GraphicsEngine
```

| Test project | Primary assembly | Line % (assembly-filtered) | Target | Regression floor (coverlet.msbuild) |
| --- | --- | ---: | ---: | ---: |
| Core unit | `RandomDungeonFighter.CoreGameEngine.dll` | **64.8** (808 tests, 2026-05-22 pass 1) | **80** | **64** |
| Graphics unit | `RandomDungeonFighter.GraphicsEngine.dll` | **22.21** (723 tests, 2026-05-22 pass 1) | **80** | **12** (session total ~13%; use module row for Gfx) |
| DAL unit | `RandomDungeonFighter.DAL.dll` | (separate gate) | — | — |

Session-wide reports include Nez/Core references; use **assembly-filtered** numbers for thresholds.

Ratchet plan: raise `Threshold` in each test csproj by ~5 points after a phase until both assemblies sustain **80%** for two consecutive full-suite runs, then set floors to **80** and enforce in CI.

## Top uncovered files (Core unit, 2026-05-22 baseline)

| File | Missed seq. points (approx.) |
| --- | ---: |
| `Gameplay/Session/GameSessionController.cs` | largest |
| `Items/Definitions/GameDataSeeder.cs` | large |
| `Creatures/Monsters/MonsterService.cs` | large |
| `Gameplay/Persistence/SaveGameSerializer.cs` | large |
| `DungeonGen/Generation/DungeonLevelGenerator.cs` | large |
| `Creatures/Monsters/MonsterAI.cs` | large |

## Top uncovered files (Graphics unit, 2026-05-22 baseline)

| File | Notes |
| --- | --- |
| `Game1.cs`, `Scenes/**` | Nez scenes; extract policies |
| `MiningSwingHandler.cs`, `DungeonHudController.cs` | Draw-heavy; extract phase math |
| `Services/World/*` | Pure logic, high ROI |
| Foreshortening strategies (Head, Torso, etc.) | Factory + strategies |

## CI

Workflow: [.github/workflows/dotnet-tests.yml](../../../.github/workflows/dotnet-tests.yml)

- Runs all four test projects on `windows-latest` for push/PR to `main`/`master`.
- Uploads OpenCover XML from Core unit tests as a build artifact.

## Regression floors (optional next step)

Per-project `coverlet.msbuild` thresholds should be set **below** current baselines (floors), not aspirational targets:

- Core unit floor: ~40% line on `RandomDungeonFighter.CoreGameEngine.dll`
- DAL floor: measure after `dotnet test RandomDungeonFighter.DAL.Tests` with assembly filter
- Graphics floor: measure on `RandomDungeonFighter.GraphicsEngine.dll` only (exclude Nez)

Do not enable failing thresholds in CI until floors are committed per assembly.
