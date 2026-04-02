# Solution Overview

**Status:** Draft
**Last Updated:** —

## Overview
The solution is a multi-project .NET solution with separation of concerns between game logic and rendering.

## Key Projects

| Project | Target | Responsibility |
|---------|--------|---------------|
| **RandomDungeonFighter.CoreGameEngine** | .NET 8 | Platform-agnostic game logic: actors, combat, items, spatial, AI, sessions |
| **RandomDungeonFighter.GraphicsEngine** | .NET 8 (Windows) | MonoGame/Nez rendering: scenes, UI, input, rendering |
| **RandomDungeonFighter.DAL** | — | Data access layer |
| **RandomDungeonFighter.Common** | — | Shared utilities and models |
| **RandomDungeonFighter.ServiceLayer** | — | Service layer |
| **RandomDungeonFighter.Automation** | — | Automation/tooling |
| **Nez** (4 sub-projects) | .NET Standard 2.0 | Third-party framework — **DO NOT MODIFY** |

## Rules

- Do not modify the Nez project (Nez-master).
- Focus changes on GraphicsEngine or CoreGameEngine.
- Ensure complete separation of concerns — only graphics rendering stays in GraphicsEngine.
- This separation facilitates swapping the graphics engine with minimal rework.

## Dependencies

```
GraphicsEngine → CoreGameEngine → Common
                                → DAL
GraphicsEngine → Nez (DO NOT MODIFY)
```
