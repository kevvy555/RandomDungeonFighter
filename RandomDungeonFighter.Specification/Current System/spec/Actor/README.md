# Actor

Everything that acts in the world. The base concept maps to `GameEntity` → `Character` in code.

## Hierarchy

- **Actor** (base) — shared properties: health, stats, identity
  - **Character** — non-AI player-controlled actors (races, classes, progression)
  - **Agent** — AI-driven creatures, animals, NPCs
    - Agent Types — species, configs, tiers, budgets
    - Agent AI — state machine, behaviours, detection, pathfinding
    - Spawning — budget system, room placement, level scaling

## Shared Systems

- **Combat** — applies to all actors (swing pipeline, damage, weapons, effects, magic)
- **Inventory** — any actor can carry items and equip gear

## Cross-References

- [WorldObject/Item](../WorldObject/Item/ItemStructure/ItemStructure.md) — items actors carry and equip
- [Magic (core)](../Magic/MagicSystem/MagicSystem.md) — magic system foundation
- [Location/Region/Segment](../Location/Region/Segment/Segment.md) — spatial context actors exist in
