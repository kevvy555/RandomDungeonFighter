# Copilot Instructions

## Documentation
- The **source of truth** for game design is `RandomDungeonFighter.Specification/docs/spec/`. Always reference spec files when implementing features.
- Documentation structure: `RandomDungeonFighter.Specification/docs/README.md` explains the full layout.
- Spec domains: Actor, WorldObject, Magic, Process, Location, GameFlow.
- Use the **Spec Agent** (`.github/agents/spec.agent.md`) for spec creation, updates, and code-analysis-driven population.
- Use the **Implementation Agent** (`.github/agents/impl.agent.md`) to implement a spec into working code. It handles clarification, planning, coding, validation, gap analysis, and master spec updates.
- When updating a spec, archive the current version to the `archive/` subfolder before editing.
- See `RandomDungeonFighter.Specification/docs/agents-guide.md` for a full user guide on both agents.

## Project Guidelines
- Menu navigation can remain in the Desktop project (no need to move MainMenu logic to Core).
- Do not modify the old RandomDungeonFighter.Desktop project - focus changes on RandomDungeonFighter.GraphicsEngine instead unless it causes a build error, then it can be modified.
- Do not make any code changes to files in the Nez project (Nez-master). All fixes and modifications should be made in the RandomDungeonFighter.GraphicsEngine or other user projects instead.
- Ensure complete separation of concerns, allowing only graphics rendering to stay in the Desktop project. This will facilitate swapping the graphics engine with minimal rework.

## Universe Architecture
- The universe architecture uses a flat grid model: one universal sparse 3D segment grid with uniform segment sizes.
- Galaxies, solar systems, and celestial bodies are named regions (groupings) within that single grid, not nested spatial volumes.
- Hierarchy is metadata, not separate grids.
- **CelestialBody** is the confirmed generic term for any physical object in the universe hierarchy (planets, asteroids, suns, moons, stations, etc.). The hierarchy is: Universe ? Galaxy ? Solar System ? CelestialBody ? (segments within its region).