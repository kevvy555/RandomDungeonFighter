# Location

Spatial hierarchy for the game world. Uses a flat grid model: one universal sparse 3D segment grid with uniform segment sizes. Hierarchy is metadata, not separate grids.

## Hierarchy

- **Universe** — top-level spatial container (`SpatialManager`)
- **World** — celestial body level: planets, asteroids, etc. (`CelestialBodyState`)
- **Region** — named bounded groupings (`Region` class, nestable, typed)
  - **Segment** — fundamental spatial grid unit (voxel grids, density maps, tiles)
- **Area** — terrain-level regions (Forest, Beach, Mountain, etc.)
  - **Site** — specific locations within areas
    - **Dungeon** — generated dungeon complexes

## Additional Systems

- **Mining** — voxel mining, ore extraction, yield calculation

## Cross-References

- [Actor/Agent/Spawning](../Actor/Agent/Spawning/Spawning.md) — agents spawn in locations
- [WorldObject/Material](../WorldObject/Material/MaterialProperties/MaterialProperties.md) — materials found in the world
- [copilot-instructions.md](../../.github/copilot-instructions.md) — universe architecture rules
