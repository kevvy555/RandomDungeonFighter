# Game Specification

The canonical reference for what the game does. Organised by domain.

**Status:** Initial structure — specs to be populated via code analysis.

## Domains

### [Actor](Actor/README.md)
Everything that acts in the world. Split into **Characters** (player-controlled) and **Agents** (AI-driven creatures, animals, NPCs). Includes **Combat** (shared across all actors) and **Inventory**.

### [WorldObject](WorldObject/README.md)
Physical things that exist in the world. **Items** (constructed objects — weapons, tools, armour) and **Materials** (raw and processed substances with physical properties).

### [Magic](Magic/Lifeforce/Lifeforce.md)
Core magic concepts that apply across domains. Lifeforce resource, magic flow, dependency rules. Domain-specific magic is under `Actor/Combat/Magic/` and `WorldObject/Material/Magic/`.

### [Process](Process/README.md)
Transformation systems. **Crafting** (building items from parts) and **Processing** (transforming raw materials into refined ones).

### [Location](Location/README.md)
Spatial hierarchy. Universe → World → Region → Area → Site. Includes Segments (spatial grid unit) and Mining.

### [GameFlow](GameFlow/README.md)
Meta-game systems. One folder per game scene/screen covering UI, navigation, and scene-specific logic.

---

## Engine & Infrastructure Domains

### [GraphicsEngine](GraphicsEngine/README.md)
Presentation layer (MonoGame/Nez). Composition root (`Game1`), scene base class, rendering subsystems (items, characters, dungeon tiles, contours), reusable UI controls/skin helpers, and keyboard input mapping.

### [ServiceLayer](ServiceLayer/ServiceLayer.md)
Thin orchestration layer between scenes and repositories. Four services (Characters, Requirements, GameSettings, DungeonService-stub). Includes `IMapper<,>` and `ServiceException`.

### [DAL](DAL/DAL.md)
All persistence. Dual-tier JSON file storage: Tier 1 (JsonFile\*Repository → `DAL/App_Data/`, used by ServiceLayer) and Tier 2 (DesktopStorageClient → `%AppData%/RandomDungeonFighter/`, used by Game1). EF `DbContext` and `UnitOfWork` are placeholder stubs.

### [Common](Common/Common.md)
Cross-cutting infrastructure. Currently contains only `CommonException` (the intended base for all game exceptions). Targets `netstandard2.0`.

### [CoreGameEngine](CoreGameEngine/README.md)
Central game logic library (`netstandard2.0` / `net8.0`). Subdivided into seven documented domains:

| Sub-domain | Spec | Summary |
|---|---|---|
| [Gameplay](CoreGameEngine/Gameplay/Gameplay.md) | ✅ | Screen state machine (`GameFlowController`), session container (`GameSession`, 3 factories), per-frame update engine (`GameSessionController` — flat/surface/space/underground navigation), generation parameters (`SessionConfig`), player movement (`CharacterMovement`). |
| [Monsters](CoreGameEngine/Monsters/Monsters.md) | ✅ | Monster species (`MonsterConfig`), AI 6-state machine (`MonsterAI` — Idle/Wander/Chase/Attack/CombatRecovery/Search/Return), simulation tiers (Full ≤50 tiles / Reduced / Dormant), spawner budget algorithm, monster weapon generation. |
| [Spatial](CoreGameEngine/Spatial/Spatial.md) | ✅ | Universal sparse 3D segment grid (`SpatialManager`, `Segment`, `SegmentAddress`), region metadata tree (Galaxy → SolarSystem → CelestialBody), player movement + wall collision (`SegmentWorld`), strength-based entity collision (`CollisionService`), A\* pathfinding (`AStarPathfinder`, `MaxExpansions=2000`). |
| [Networking](CoreGameEngine/Networking/Networking.md) | ✅ | LAN multiplayer via UDP discovery (port 54545, TTL 5s) + TCP host/join (port 54546). `MultiplayerManager` with `ConcurrentDictionary` state. Six message types. `PlayerState.ToSpatialCoordinate()` for spatial sync. |
| [Commands](CoreGameEngine/Commands/Commands.md) | ✅ | Type-dispatched command pattern. `CommandDispatcher` (type-keyed handler registry). Inventory commands (Add/Remove/Store). Equipment commands (Equip/Unequip with `PreviousItemId`). `ICommand` / `ICommandResult` markers. |
| [Simulation](CoreGameEngine/Simulation/Simulation.md) | ✅ | 12-step deterministic combat pipeline (`CombatResolutionService`). Part-sourced effects (`EffectsEngine`). Instability thresholds → collapse (`InstabilityEngine`). Structural stress bridge (`StressSolver`). Magic lifeforce drain (`MagicFlowSolver`). Bounded detachment cascade (`DetachCascadeService`). |
| [Persistence](CoreGameEngine/Persistence/Persistence.md) | ✅ | JSON serialisation via `System.Text.Json` + atomic writes. `ItemSerializer` (item graph ↔ DTO). `PartLibraryStorage` (authored parts). `GameDefinitionsStorage` (master definitions). Four DTO groups (Item/Character/Session/PartLibrary). `DtoMapping` static partial class. Runtime state (`StressState`, `MagicState`) never persisted. |

## Spec File Template

Each spec file should follow this structure:

```markdown
# {Feature Name}

**Status:** Draft | In Review | Complete
**Last Updated:** {date}

## Overview
Brief description of what this feature/system does.

## Core Concepts
Key terms and definitions.

## Behaviour
Detailed rules, mechanics, formulas.

## Data Model
Key data structures and their relationships.

## Rules & Constraints
Business rules, limits, edge cases.

## Cross-References
Links to related specs.
```
