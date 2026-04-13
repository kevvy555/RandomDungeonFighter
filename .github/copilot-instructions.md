# Copilot Instructions

## Documentation
- The **source of truth** for game design is `RandomDungeonFighter.Specification/docs/spec/`. Always reference spec files when implementing features.
- Documentation structure: `RandomDungeonFighter.Specification/docs/README.md` explains the full layout.
- Spec domains: Actor, WorldObject, Magic, Process, Location, GameFlow.
- Use the **Spec Agent** (`.github/agents/spec.agent.md`) for spec creation, updates, and code-analysis-driven population.
- Use the **Implementation Agent** (`.github/agents/impl.agent.md`) to implement a spec into working code. It handles clarification, planning, coding, validation, gap analysis, and master spec updates.
- When updating a spec, archive the current version to the `archive/` subfolder before editing.
- See `RandomDungeonFighter.Specification/docs/agents-guide.md` for a full user guide on both agents.

## Purpose

This repository uses a three-project architecture:

- **GraphicsEngine** — rendering, visual presentation, input-to-presentation wiring, MonoGame/Nez integration
- **Core** — gameplay logic, domain rules, state transitions, UI screen flow logic, engine-agnostic orchestration
- **DataAccess** — persistence, repositories, loading, saving, definitions, configuration-backed data

The architecture is intentionally designed so `Core` remains portable and can survive a future engine change, including a possible move to a 3D engine.

## Global Rules

1. **Protect project boundaries**
   - `GraphicsEngine` must not contain gameplay/domain rules.
   - `Core` must not depend on MonoGame, Nez, or rendering-specific implementation details.
   - `DataAccess` must not contain gameplay or rendering logic.

2. **Keep Core engine-agnostic**
   - Do not use MonoGame or Nez types in `Core`.
   - Use Core-defined models, commands, interfaces, state objects, and domain abstractions.

3. **Prefer Nez inside GraphicsEngine**
   - When working in `GraphicsEngine`, use Nez patterns and features where they are a good fit.
   - Only drop to raw MonoGame when there is a clear reason.

4. **Follow SOLID and DRY**
   - Small focused classes and methods.
   - One clear responsibility per class.
   - Avoid duplication.
   - Prefer composition and interfaces over brittle condition-heavy code.

5. **Write production-ready code**
   - No pseudo-code, placeholders, TODO-only implementations, or half-finished flows unless explicitly requested.
   - Complete related interfaces, registrations, mappings, validation, and wiring.

6. **Keep code readable and testable**
   - Use intention-revealing names.
   - Prefer guard clauses over deep nesting.
   - Inject dependencies.
   - Avoid hidden global state and static mutable state.

7. **Handle errors and edge cases explicitly**
   - Validate inputs and assumptions at the correct boundary.
   - Do not swallow exceptions.
   - Consider nullability, invalid ranges, lifecycle timing, missing assets, and persistence failures.

8. **Follow existing project conventions**
   - Match the repository’s established naming, folder layout, DI style, async patterns, logging approach, and coding conventions.
   - Reuse established patterns before introducing new ones.
9. Never use non ASCII characters when outputting text on a User Interface

10. Every time we start analysis on a new feature or systme refinement we should create a folder in C:\Users\Kevin\source\repos\RandomDungeonFighter2\RandomDungeonFighter.Specification\Planning And Implmentation\ this will store all the documents for that piece of work.

## How Copilot Should Work

When implementing a change, Copilot should:

1. identify which project the change belongs to
2. preserve separation between rendering, game logic, and persistence
3. keep `Core` independent from MonoGame and Nez
4. prefer Nez-based solutions inside `GraphicsEngine` where appropriate
5. identify all impacted files and complete the change end-to-end
6. avoid hacks, shortcuts, and one-off fixes that damage future portability

## Scoped Instruction Files

Use the more detailed rules in these files when working in the relevant areas:

- `GraphicsEngine.instructions.md`
- `Core.instructions.md`
- `DataAccess.instructions.md`

## Final Principle

Always prefer:
- clarity over cleverness
- explicitness over hidden behavior
- composition over duplication
- maintainability over short-term speed
- engine-independent Core logic over convenience-based coupling

## Universe Architecture
- The universe architecture uses a flat grid model: one universal sparse 3D segment grid with uniform segment sizes.
- Galaxies, solar systems, and celestial bodies are named regions (groupings) within that single grid, not nested spatial volumes.
- Hierarchy is metadata, not separate grids.
- **CelestialBody** is the confirmed generic term for any physical object in the universe hierarchy (planets, asteroids, suns, moons, stations, etc.). The hierarchy is: Universe ? Galaxy ? Solar System ? CelestialBody ? (segments within its region).