# Random Dungeon Fighter — Documentation

This is the **source of truth** for the game's design, architecture, and implementation planning.

## Structure

| Folder | Purpose |
|--------|---------|
| [`spec/`](spec/README.md) | **Game Specification** — what the game does. Organised by domain. |
| [`architecture/`](architecture/README.md) | **Technical Architecture** — how the solution is structured. |
| [`implementation/`](implementation/README.md) | **Implementation Plans** — ephemeral work plans (active and completed). |
| [`archive/`](archive/README.md) | **Archived Documentation** — old docs migrated from project folders. |

## Conventions

### Spec Files
- Each spec feature has its own folder containing a single `.md` file (the **current** version) and an `archive/` subfolder.
- The current file never carries a version number — it is always the latest.
- When a spec is updated, the previous version is copied to `archive/<filename>-vN.md` before editing.
- Example: `spec/Actor/Agent/AgentAI/AgentAI.md` → archived as `spec/Actor/Agent/AgentAI/archive/AgentAI-v1.md`.

### Cross-References
- Specs reference each other using relative markdown links: `[Magic System](../../Magic/MagicSystem/MagicSystem.md)`.
- Cross-cutting concepts (e.g., Magic) have a core spec under their own domain plus domain-specific sections under the consuming domains.

### Agents
- Custom AI agents that operate on this documentation are defined in `.github/agents/`.
- The **Spec Agent** (`spec.agent.md`) manages spec creation, refinement, versioning, and code-analysis.
- The **Implementation Agent** (`impl.agent.md`) drives feature implementation from spec through to code and spec updates.
- See `docs/agents-guide.md` for the full user guide on both agents.
- Agents read spec files as context — keep specs focused and well-structured.

### Implementation Artifacts
- Each implementation effort gets its own folder under `implementation/active/{feature-slug}/`.
- Artifacts include: `questions.md`, `clarified-spec.md`, `implementation-plan.md`, `progress.md`, `gap-analysis.md`.
- On completion, the folder moves to `implementation/completed/{feature-slug}/` as a full implementation trail.

## Domain Map

```
spec/
├── Actor/           — Characters, Agents (AI), Combat, Inventory
├── WorldObject/     — Items, Materials
├── Magic/           — Core magic concepts (Lifeforce, Magic System)
├── Process/         — Crafting, Processing
├── Location/        — Universe, World, Region, Area, Mining
└── GameFlow/        — One folder per game scene/screen
```
