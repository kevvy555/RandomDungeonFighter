---
description: Random Dungeon Fighter — solution architecture, boundaries, coding standards, universe model, and agent workflow
alwaysApply: true
---

# Random Dungeon Fighter — project rules

## Purpose

This repository uses a three-project architecture:

- **GraphicsEngine** (`RandomDungeonFighter.GraphicsEngine`) — rendering, visual presentation, input-to-presentation wiring, MonoGame/Nez integration
- **Core** (`RandomDungeonFighter.CoreGameEngine`) — gameplay logic, domain rules, state transitions, UI screen flow logic, engine-agnostic orchestration
- **DataAccess** (`RandomDungeonFighter.DAL`) — persistence, repositories, loading, saving, definitions, configuration-backed data

The architecture keeps **Core** portable so it can survive a future engine change, including a possible move to a 3D engine.

## Global rules

1. **Protect project boundaries**
   - `GraphicsEngine` must not contain gameplay/domain rules.
   - `Core` must not depend on MonoGame, Nez, or rendering-specific implementation details.
   - `DataAccess` must not contain gameplay or rendering logic.

2. **Keep Core engine-agnostic**
   - Do not use MonoGame or Nez types in `Core`.
   - Use Core-defined models, commands, interfaces, state objects, and domain abstractions.

3. **Prefer Nez inside GraphicsEngine**
   - In `GraphicsEngine`, use Nez patterns and features where they are a good fit.
   - Drop to raw MonoGame only when there is a clear reason.

4. **Follow SOLID and DRY**
   - Small focused classes and methods; one clear responsibility per class.
   - Avoid duplication; prefer composition and interfaces over brittle condition-heavy code.

5. **Write production-ready code**
   - No pseudo-code, placeholders, TODO-only implementations, or half-finished flows unless explicitly requested.
   - Complete related interfaces, registrations, mappings, validation, and wiring.

6. **Keep code readable and testable**
   - Intention-revealing names; guard clauses over deep nesting; inject dependencies.
   - Avoid hidden global state and static mutable state.

7. **Handle errors and edge cases explicitly**
   - Validate inputs and assumptions at the correct boundary; do not swallow exceptions.
   - Consider nullability, invalid ranges, lifecycle timing, missing assets, and persistence failures.

8. **Follow existing project conventions**
   - Match naming, folder layout, DI style, async patterns, logging, and coding conventions already in the repo.
   - Reuse established patterns before introducing new ones.

9. **UI text**
   - Never use non-ASCII characters when outputting text on a user interface.

10. **Specification / planning docs**
    - When starting analysis on a new feature or system refinement, create a folder under `Documentation/Planning And Implementation` for all documents for that effort.

11. When writing unit tests, always create a folder structure (if it doesnt exist) and file to match the file been tested, format: {nameoffilebeentested}Test.{extension}

12. Always write a unit test when we add new code. Always write new or modify existing unit tests when we change existing code. 

13. Always replace old systems and services rather than add a legacy support path.

14. When implemeting a new service make sure we arent duplicating existing systems to avoid multiple legacy and new systems doing the same work.

15. Once an implmentation is completed and ready for testing run the full unit test suite to ensure no regression. Any regressions which have happened must be investigated and fixed.

16. Never make commits to the git repository. Never added todo in implmentation plans to make commits.

17. If you need to create scripts, test file or any temporary data put it in the `AI Temp` folder

## Definitions and presentation (avoid tactical debt)

15. **Authoritative data over hardcoded maps**
    - Gameplay-facing identifiers (`DefinitionId`, material ids, part ids) and anything players or content authors can extend (materials, parts, recipes, visuals) must be driven by **definitions** (`MaterialDef`, `PartDef`, JSON under DAL, seeded documents), not by **static dictionaries in Core** keyed by magic strings.
    - Do not add or grow long-lived `Dictionary<string, …>` / switch-on-id tables in Core for content that belongs in definition data. If a map is the only short-term option, it must be **tiny**, **documented as temporary**, and replaced by definition fields or loaded data in the same change series.

16. **When consolidating duplicated logic, upgrade the model — do not only centralize strings**
    - If the same mapping (e.g. material id to asset path, part id to texture) appears in more than one project or file, the fix is: **extend the definition model or persistence layer**, then **delete** the duplicates. Centralizing the same strings into a new Core static class counts as DRY but still fails this rule unless definitions are updated in the same effort.

17. **Separation of "what exists" vs "how it draws"**
    - Core may hold **engine-agnostic presentation hints** that are stable across engines (e.g. optional `SpriteRef`, swatch id, or logical "material family") if they are part of the definition contract.
    - Arbitrary MonoGame content paths may live in definitions or Graphics-side registries that **read** definitions; do not treat ad hoc path strings in Core services as the long-term source of truth without an explicit rule exception from the user.

18. **Pause and propose before tactical shortcuts**
    - Before introducing a new cross-cutting static map, hidden defaults, or "resolver" that encodes content policy in code, **stop** and either: extend `MaterialDef` / `PartDef` / game definitions JSON, or add a short note in `Documentation/` explaining why data cannot move yet and a follow-up to remove the map. Prefer the data move unless the user explicitly asks for the smallest possible patch only.

## How the agent should work

When implementing a change:

1. Identify which project the change belongs to. If the change would add more than a handful (roughly more than five) of new entries to a static id-to-artifact map, extend definitions or DAL instead unless the user explicitly requests a minimal patch only.
2. Preserve separation between rendering, game logic, and persistence.
3. Keep `Core` independent from MonoGame and Nez.
4. Prefer Nez-based solutions inside `GraphicsEngine` where appropriate.
5. Identify all impacted files and complete the change end-to-end.
6. Avoid hacks, shortcuts, and one-off fixes that damage future portability.

## Principles

Prefer: clarity over cleverness; explicitness over hidden behavior; composition over duplication; maintainability over short-term speed; engine-independent Core logic over convenience-based coupling.


